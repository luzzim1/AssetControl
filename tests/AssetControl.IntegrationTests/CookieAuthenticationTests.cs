using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using AssetControl.API.Authentication;
using AssetControl.Application.DTOs;
using AssetControl.Application.Interfaces.Services;
using AssetControl.Infrastructure.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Net.Http.Headers;

namespace AssetControl.IntegrationTests;

[Collection("SQL Server")]
public sealed class CookieAuthenticationTests(SqlServerFixture fixture)
{
    // Each scenario has its own host/rate limiter, with the fixture's dedicated test database.
    private WebApplicationFactory<Program> NewFactory() => fixture.Factory.WithWebHostBuilder(_ => { });

    private static HttpClient CreateClient(WebApplicationFactory<Program> factory, bool cookies = true) =>
        factory.CreateClient(new()
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false,
            HandleCookies = cookies
        });

    private static async Task<string> Csrf(HttpClient client)
    {
        using var response = await client.GetAsync("/api/auth/csrf");

        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();

        return json.GetProperty("requestToken").GetString()!;
    }

    private async Task<HttpResponseMessage> Login(HttpClient client)
    {
        client.DefaultRequestHeaders.Remove(SessionCookie.AntiforgeryHeader);
        client.DefaultRequestHeaders.Add(SessionCookie.AntiforgeryHeader, await Csrf(client));

        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginInput(fixture.AdminEmail, fixture.Password));

        response.EnsureSuccessStatusCode();
        client.DefaultRequestHeaders.Remove(SessionCookie.AntiforgeryHeader);

        return response;
    }

    private static SetCookieHeaderValue AuthCookie(HttpResponseMessage response) => response.Headers
        .GetValues(HeaderNames.SetCookie)
        .Select(value => SetCookieHeaderValue.Parse(value))
        .Single(cookie => cookie.Name == SessionCookie.Name);

    [SqlFact]
    public async Task Login_sets_protected_cookie_and_reload_restores_the_same_session_without_exposing_jwt()
    {
        using var factory = NewFactory();
        using var client = CreateClient(factory);
        using var login = await Login(client);

        var cookie = AuthCookie(login);
        var body = await login.Content.ReadFromJsonAsync<JsonElement>();
        var session = body.Deserialize<SessionResponse>(new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
        var token = new JwtSecurityTokenHandler().ReadJwtToken(cookie.Value.ToString());

        Assert.True(cookie.HttpOnly && cookie.Secure && cookie.SameSite == SameSiteMode.Strict);
        Assert.True(cookie.Path == "/" && !cookie.Domain.HasValue);
        Assert.Equal(session.ExpiresAt, cookie.Expires);
        Assert.Equal(session.ExpiresAt.UtcDateTime, token.ValidTo);
        Assert.False(body.TryGetProperty("accessToken", out _));
        Assert.False(body.TryGetProperty("token", out _));
        Assert.Equal(Roles.Administrator, session.User.Role);

        // A document reload discards JavaScript memory, while the browser keeps the cookie.
        foreach (var path in new[] { "/", "/api/auth/me", "/api/assets", "/api/dashboard", "/", "/api/auth/me" })
        {
            using var response = await client.GetAsync(path);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            if (path == "/api/auth/me")
            {
                var restored = (await response.Content.ReadFromJsonAsync<SessionResponse>())!;

                Assert.Equal(session.User.Id, restored.User.Id);
                Assert.Equal(session.ExpiresAt, restored.ExpiresAt);
            }
        }
    }

    [SqlFact]
    public async Task Csrf_rejects_missing_invalid_foreign_and_pre_login_tokens_before_allowing_logout()
    {
        using var factory = NewFactory();
        using var client = CreateClient(factory);
        using var foreign = CreateClient(factory);

        var input = new LoginInput(fixture.AdminEmail, fixture.Password);
        using var unprotectedLogin = await client.PostAsJsonAsync("/api/auth/login", input);

        Assert.Equal(HttpStatusCode.BadRequest, unprotectedLogin.StatusCode);

        var anonymousToken = await Csrf(client);
        using var login = await Login(client);

        foreach (var token in new string?[] { null, "invalid", await Csrf(foreign), anonymousToken })
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/logout");
            if (token != null)
                request.Headers.Add(SessionCookie.AntiforgeryHeader, token);

            using var rejected = await client.SendAsync(request);

            Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/auth/me")).StatusCode);
        }

        client.DefaultRequestHeaders.Add(SessionCookie.AntiforgeryHeader, await Csrf(client));
        using var logout = await client.PostAsync("/api/auth/logout", null);

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.True(string.IsNullOrEmpty(AuthCookie(logout).Value.ToString()));
        Assert.True(AuthCookie(logout).Expires < DateTimeOffset.UtcNow);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
    }

    [SqlFact]
    public async Task Logout_revokes_other_sessions_and_replayed_cookies_via_identity_security_stamp()
    {
        using var factory = NewFactory();
        using var first = CreateClient(factory);
        using var second = CreateClient(factory);
        using var replay = CreateClient(factory, cookies: false);
        using var firstLogin = await Login(first);
        using var secondLogin = await Login(second);

        var cookie = AuthCookie(secondLogin);

        replay.DefaultRequestHeaders.Add(HeaderNames.Cookie, $"{cookie.Name}={cookie.Value}");
        first.DefaultRequestHeaders.Add(SessionCookie.AntiforgeryHeader, await Csrf(first));
        using var logout = await first.PostAsync("/api/auth/logout", null);

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await second.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await replay.GetAsync("/api/auth/me")).StatusCode);
    }

    [SqlFact]
    public async Task Missing_expired_and_tampered_jwts_are_rejected_while_native_bearer_compatibility_is_preserved()
    {
        using var factory = NewFactory();
        using var client = CreateClient(factory);
        using var raw = CreateClient(factory, cookies: false);
        using var login = await Login(client);

        var cookie = AuthCookie(login);
        var handler = new JwtSecurityTokenHandler();
        var original = handler.ReadJwtToken(cookie.Value.ToString());
        var jwt = factory.Services.GetRequiredService<IOptions<JwtSettings>>().Value;
        var expired = handler.WriteToken(new JwtSecurityToken(
            jwt.Issuer,
            jwt.Audience,
            original.Claims.Where(claim => claim.Type is not "exp" and not "nbf" and not "iat"),
            DateTime.UtcNow.AddMinutes(-3),
            DateTime.UtcNow.AddMinutes(-2),
            new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
                SecurityAlgorithms.HmacSha256)));

        foreach (var value in new[] { "", expired, cookie.Value + "tampered" })
        {
            raw.DefaultRequestHeaders.Remove(HeaderNames.Cookie);
            if (value.Length > 0)
                raw.DefaultRequestHeaders.Add(HeaderNames.Cookie, $"{SessionCookie.Name}={value}");

            using var response = await raw.GetAsync("/api/auth/me");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            Assert.True(string.IsNullOrEmpty(AuthCookie(response).Value.ToString()));
        }

        raw.DefaultRequestHeaders.Remove(HeaderNames.Cookie);
        raw.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", cookie.Value.ToString());

        Assert.Equal(HttpStatusCode.OK, (await raw.GetAsync("/api/assets")).StatusCode);
    }
}
