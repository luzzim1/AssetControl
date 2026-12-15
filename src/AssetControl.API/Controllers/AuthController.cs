using System.Globalization;
using AssetControl.API.Authentication;
using AssetControl.Application.DTOs;
using AssetControl.Application.Interfaces.Services;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AssetControl.API.Controllers;

[ApiController, Route("api/auth"), Authorize]
public sealed class AuthController(IAuthService service, IAntiforgery antiforgery) : ControllerBase
{
    [HttpGet("csrf"), AllowAnonymous]
    public IActionResult Csrf() => Ok(new { RequestToken = antiforgery.GetAndStoreTokens(HttpContext).RequestToken });

    [HttpPost("login"), AllowAnonymous, EnableRateLimiting("login")]
    public async Task<SessionResponse> Login(LoginInput input, CancellationToken ct)
    {
        var result = await service.LoginAsync(input, ct);
        var expiresAt = DateTimeOffset.FromUnixTimeSeconds(result.ExpiresAt.ToUnixTimeSeconds());

        SessionCookie.Write(Response, result.AccessToken, expiresAt);

        return new(expiresAt, result.User);
    }

    [HttpGet("me")]
    public async Task<SessionResponse> Me(CancellationToken ct)
    {
        var user = await service.MeAsync(ct);
        var expiresAt = DateTimeOffset.FromUnixTimeSeconds(
            long.Parse(User.FindFirst("exp")!.Value, CultureInfo.InvariantCulture));

        return new(expiresAt, user);
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        await service.LogoutAsync(ct);

        SessionCookie.Delete(Response);

        return NoContent();
    }

    [HttpPut("password")]
    public async Task<IActionResult> Password(PasswordInput input, CancellationToken ct)
    {
        await service.ChangePasswordAsync(input, ct);

        SessionCookie.Delete(Response);

        return NoContent();
    }
}

[ApiController, Route("api/users"), Authorize(Roles = Roles.Administrator)]
public sealed class UsersController(IAuthService service) : ControllerBase
{
    [HttpGet]
    public Task<Page<UserDto>> List([FromQuery] PageQuery q, CancellationToken ct) =>
        service.ListAsync(q, ct);

    [HttpPost]
    public async Task<IActionResult> Create(UserInput input, CancellationToken ct)
    {
        var result = await service.CreateAsync(input, ct);

        return Created($"/api/users/{result.Id}", result);
    }

    [HttpPut("{id}")]
    public Task<UserDto> Update(string id, UserUpdate input, CancellationToken ct) =>
        service.UpdateAsync(id, input, ct);
}
