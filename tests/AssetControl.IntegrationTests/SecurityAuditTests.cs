using System.Collections.Concurrent;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using AssetControl.API.Authentication;
using AssetControl.Application.DTOs;
using AssetControl.Application.Interfaces.Repositories;
using AssetControl.Application.Interfaces.Services;
using AssetControl.Domain.Entities;
using AssetControl.Domain.Enums;
using AssetControl.Infrastructure.Authentication;
using AssetControl.Infrastructure.Identity;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Mvc.Testing.Handlers;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Xunit.Abstractions;

namespace AssetControl.IntegrationTests;

[Collection("SQL Server")]
public sealed class SecurityAuditTests(SqlServerFixture fixture, ITestOutputHelper output)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private WebApplicationFactory<Program> NewFactory() => fixture.Factory.WithWebHostBuilder(_ => { });

    private static HttpClient Client(WebApplicationFactory<Program> factory, bool csrf = true) => csrf
        ? factory.CreateDefaultClient(new Uri("https://localhost"), new AntiforgeryHandler(), new CookieContainerHandler())
        : factory.CreateClient(new() { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });

    private async Task<HttpClient> Login(WebApplicationFactory<Program> factory, string? email = null)
    {
        var client = Client(factory);
        using var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginInput(email ?? fixture.AdminEmail, fixture.Password));

        response.EnsureSuccessStatusCode();

        return client;
    }

    private static async Task<T> Read<T>(HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<T>(Json))!;
    }

    private static async Task<T> Post<T>(HttpClient client, string path, object input)
    {
        using var response = await client.PostAsJsonAsync(path, input, Json);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        return await Read<T>(response);
    }

    private async Task<(AssetDto Asset, EmployeeDto Employee, DirectoryDto Category, DirectoryDto Department)> Setup(
        HttpClient client)
    {
        var key = Guid.NewGuid().ToString("N");
        var category = await Post<DirectoryDto>(client, "/api/categories",
            new DirectoryInput($"Categoria {key}", null, true, null));
        var department = await Post<DirectoryDto>(client, "/api/departments",
            new DirectoryInput($"Departamento {key}", null, true, null));
        var employee = await Post<EmployeeDto>(client, "/api/employees", new EmployeeInput(
            "Pessoa fictícia", $"audit-{key}@example.test", key, "Analista", department.Id, true, null));
        var asset = await Post<AssetDto>(client, "/api/assets", new AssetInput(
            "Ativo fictício", $"AUD-{key}", null, category.Id, department.Id, "Teste", "Teste",
            DateOnly.FromDateTime(DateTime.UtcNow), 100, null, null));

        return (asset, employee, category, department);
    }

    [SqlFact]
    public async Task Role_matrix_and_resource_scope_resist_direct_access_and_filter_manipulation()
    {
        using var factory = NewFactory();
        using var anonymous = Client(factory);
        using var admin = await Login(factory);
        var graph = await Setup(admin);
        var suffix = Guid.NewGuid().ToString("N");
        var technicianEmail = $"technician-{suffix}@example.test";
        var employeeEmail = $"employee-{suffix}@example.test";

        await Post<UserDto>(admin, "/api/users",
            new UserInput("Técnico fictício", technicianEmail, fixture.Password, Roles.Technician, null));
        await Post<UserDto>(admin, "/api/users",
            new UserInput("Colaborador fictício", employeeEmail, fixture.Password, Roles.Employee, graph.Employee.Id));

        using var technician = await Login(factory, technicianEmail);
        using var employee = await Login(factory, employeeEmail);

        foreach (var path in new[] { "/api/users", "/api/audit-logs", "/api/dashboard", "/api/assets", "/api/employees" })
            Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(path)).StatusCode);

        foreach (var path in new[] { "/api/users", "/api/audit-logs" })
        {
            Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync(path)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await technician.GetAsync(path)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await employee.GetAsync(path)).StatusCode);
        }

        Assert.Equal(HttpStatusCode.OK, (await technician.GetAsync("/api/dashboard")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await employee.GetAsync("/api/dashboard")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await employee.GetAsync($"/api/assets/{graph.Asset.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await employee.GetAsync($"/api/assets/{graph.Asset.Id}/movements")).StatusCode);
        Assert.Empty((await Read<Page<AssetDto>>(await employee.GetAsync($"/api/assets?employeeId={graph.Employee.Id}"))).Items);

        using var escalation = await technician.PostAsJsonAsync("/api/users", new
        {
            name = "Tentativa",
            email = $"denied-{suffix}@example.test",
            password = fixture.Password,
            role = Roles.Administrator
        });
        using var operation = await employee.PostAsJsonAsync($"/api/assets/{graph.Asset.Id}/retire",
            new AssetOperation(graph.Asset.Version, null, null, null));

        Assert.Equal(HttpStatusCode.Forbidden, escalation.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, operation.StatusCode);
    }

    [SqlFact]
    public async Task Extra_json_properties_do_not_change_protected_asset_or_identity_properties()
    {
        using var factory = NewFactory();
        using var admin = await Login(factory);
        var graph = await Setup(admin);
        var requestedId = Guid.NewGuid();
        var key = Guid.NewGuid().ToString("N");

        var asset = await Post<AssetDto>(admin, "/api/assets", new
        {
            id = requestedId,
            name = "DTO seguro",
            code = $"MASS-{key}",
            categoryId = graph.Category.Id,
            departmentId = graph.Department.Id,
            manufacturer = "Teste",
            model = "Teste",
            acquiredOn = "2026-01-01",
            acquisitionCost = 1,
            status = "Retired",
            assignments = new[] { new { employeeId = graph.Employee.Id } },
            actorId = "untrusted",
            createdAt = "1900-01-01"
        });
        var account = await Post<UserDto>(admin, "/api/users", new
        {
            name = "Conta fictícia",
            email = $"mass-{key}@example.test",
            password = fixture.Password,
            role = Roles.Technician,
            roles = new[] { Roles.Administrator },
            isActive = false,
            securityStamp = "untrusted",
            passwordHash = "untrusted",
            id = "untrusted"
        });

        await using var db = fixture.NewContext();
        var stored = await db.Users.SingleAsync(user => user.Id == account.Id);
        var otherHash = await db.Users.Where(user => user.Email == fixture.AdminEmail)
            .Select(user => user.PasswordHash).SingleAsync();

        Assert.False(asset.Id == requestedId);
        Assert.Equal(AssetStatus.Available, asset.Status);
        Assert.Null(asset.EmployeeId);
        Assert.Equal(0, await db.Assignments.CountAsync(assignment => assignment.AssetId == asset.Id));
        Assert.True(stored.IsActive);
        Assert.False(stored.SecurityStamp == "untrusted" || stored.PasswordHash == "untrusted" || stored.Id == "untrusted");
        Assert.False(stored.PasswordHash == fixture.Password);
        Assert.False(stored.PasswordHash == otherHash);
        Assert.Equal(Roles.Technician, account.Role);
    }

    [SqlFact]
    public async Task Search_quotes_are_data_and_invalid_inputs_do_not_write_or_leak_internal_details()
    {
        using var factory = NewFactory();
        using var admin = await Login(factory);
        var graph = await Setup(admin);
        var literal = $"audit-{Guid.NewGuid():N}' OR '1'='1' --";
        var category = await Post<DirectoryDto>(admin, "/api/categories",
            new DirectoryInput(literal, null, true, null));
        var found = await Read<Page<DirectoryDto>>(await admin.GetAsync(
            $"/api/categories?search={Uri.EscapeDataString(literal)}"));

        Assert.Equal(category.Id, Assert.Single(found.Items).Id);
        Assert.Empty((await Read<Page<AssetDto>>(await admin.GetAsync($"/api/assets?search={Uri.EscapeDataString(literal)}"))).Items);

        foreach (var path in new[] { "/api/assets?pageSize=101", "/api/assets?page=2147483647", "/api/assets?status=999" })
            Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync(path)).StatusCode);

        using var longSearch = await admin.GetAsync($"/api/assets?search={new string('x', 161)}");
        using var longName = await admin.PostAsJsonAsync("/api/categories",
            new DirectoryInput(new string('x', 161), null, true, null));
        using var missingName = await admin.PostAsJsonAsync("/api/categories", new DirectoryInput(" ", null, true, null));

        Assert.Equal(HttpStatusCode.BadRequest, longSearch.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, longName.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, missingName.StatusCode);

        using var invalidJson = await admin.PostAsync("/api/assets",
            new StringContent("{", Encoding.UTF8, "application/json"));
        using var negative = await admin.PostAsJsonAsync("/api/assets", new AssetInput(
            "Inválido", "NEGATIVE", null, graph.Category.Id, graph.Department.Id, "Teste", "Teste",
            DateOnly.FromDateTime(DateTime.UtcNow), -1, null, null), Json);

        Assert.Equal(HttpStatusCode.BadRequest, invalidJson.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, negative.StatusCode);

        var problem = await negative.Content.ReadAsStringAsync();

        Assert.False(problem.Contains("SqlException") || problem.Contains("StackTrace") || problem.Contains("ConnectionStrings"));

        await using var db = fixture.NewContext();

        Assert.False(await db.Assets.AnyAsync(asset => asset.Code == "NEGATIVE"));
    }

    [SqlFact]
    public async Task Missing_acquisition_date_is_rejected_instead_of_persisting_the_default_date()
    {
        using var factory = NewFactory();
        using var admin = await Login(factory);
        var graph = await Setup(admin);

        using var response = await admin.PostAsJsonAsync("/api/assets", new
        {
            name = "Sem data",
            code = $"DATE-{Guid.NewGuid():N}",
            categoryId = graph.Category.Id,
            departmentId = graph.Department.Id,
            manufacturer = "Teste",
            model = "Teste",
            acquisitionCost = 1
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [SqlFact]
    public async Task Failed_duplicate_write_rolls_back_the_asset_and_its_audit_event()
    {
        using var factory = NewFactory();
        using var admin = await Login(factory);
        var graph = await Setup(admin);
        await using var before = fixture.NewContext();
        var initialAssets = await before.Assets.CountAsync();
        var initialAudit = await before.AuditLogs.CountAsync();

        using var duplicate = await admin.PostAsJsonAsync("/api/assets", new AssetInput(
            "Duplicado", graph.Asset.Code, null, graph.Category.Id, graph.Department.Id, "Teste", "Teste",
            DateOnly.FromDateTime(DateTime.UtcNow), 1, null, null), Json);

        await using var after = fixture.NewContext();

        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Equal(initialAssets, await after.Assets.CountAsync());
        Assert.Equal(initialAudit, await after.AuditLogs.CountAsync());
    }

    [SqlFact]
    public async Task Concurrent_maintenance_has_one_winner_and_preserves_final_database_state()
    {
        var errors = new ErrorRecorder();
        using var factory = fixture.Factory.WithWebHostBuilder(builder => builder.ConfigureLogging(logging =>
            logging.ClearProviders().AddProvider(errors)));
        using var admin = await Login(factory);
        var graph = await Setup(admin);

        var replies = await Task.WhenAll(Enumerable.Range(0, 2).Select(_ => admin.PostAsJsonAsync(
            "/api/maintenances",
            new MaintenanceInput(graph.Asset.Id, graph.Asset.Version, "Teste", MaintenanceType.Corrective, "Teste"),
            Json)));

        await using var db = fixture.NewContext();
        var asset = await db.Assets.SingleAsync(value => value.Id == graph.Asset.Id);
        output.WriteLine("Concurrent maintenance statuses: " + string.Join(", ", replies.Select(reply => (int)reply.StatusCode)));
        output.WriteLine("Sanitized SQL error numbers: " + string.Join(", ", errors.SqlErrors.Distinct()));
        output.WriteLine("Sanitized exception types: " + string.Join(", ", errors.Types.Distinct()));

        Assert.Equal(1, await db.Maintenances.CountAsync(value => value.AssetId == asset.Id && value.Status == MaintenanceStatus.Open));
        Assert.Equal(AssetStatus.InMaintenance, asset.Status);
        Assert.Single(replies, reply => reply.StatusCode == HttpStatusCode.Created);
        Assert.Single(replies, reply => reply.StatusCode == HttpStatusCode.Conflict);
    }

    [SqlFact]
    public async Task Controlled_login_failures_lock_the_account_and_login_rate_limit_returns_429()
    {
        using var factory = NewFactory();
        using var admin = await Login(factory);
        var email = $"lockout-{Guid.NewGuid():N}@example.test";
        await Post<UserDto>(admin, "/api/users",
            new UserInput("Conta fictícia", email, fixture.Password, Roles.Technician, null));

        using var attacker = Client(factory);

        for (var attempt = 0; attempt < 5; attempt++)
        {
            using var failed = await attacker.PostAsJsonAsync("/api/auth/login", new LoginInput(email, "Invalid!12345"));

            Assert.Equal(HttpStatusCode.Unauthorized, failed.StatusCode);
        }

        await using var db = fixture.NewContext();
        var user = await db.Users.AsNoTracking().SingleAsync(value => value.Email == email);

        Assert.True(user.LockoutEnabled && user.LockoutEnd > DateTimeOffset.UtcNow);

        using var locked = await attacker.PostAsJsonAsync("/api/auth/login", new LoginInput(email, fixture.Password));

        Assert.Equal(HttpStatusCode.Unauthorized, locked.StatusCode);

        using var rateFactory = NewFactory();
        using var rateClient = Client(rateFactory);

        for (var attempt = 0; attempt < 11; attempt++)
        {
            using var reply = await rateClient.PostAsJsonAsync("/api/auth/login",
                new LoginInput("absent@example.test", "Invalid!12345"));

            Assert.Equal(attempt < 10 ? HttpStatusCode.Unauthorized : HttpStatusCode.TooManyRequests, reply.StatusCode);
        }
    }

    [SqlFact]
    public async Task Error_responses_keep_security_headers_and_do_not_disclose_exception_details()
    {
        using var factory = fixture.Factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.Replace(ServiceDescriptor.Scoped<IHistoryRepository, FailingHistory>())));
        using var admin = await Login(factory);

        using var response = await admin.GetAsync("/api/dashboard");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.False(body.Contains("AUDIT_PRIVATE_CANARY") || body.Contains("InvalidOperationException"));
        Assert.True(response.Headers.Contains("Content-Security-Policy"));
        Assert.True(response.Headers.Contains("X-Content-Type-Options"));
        Assert.True(response.Headers.CacheControl?.NoStore);
    }

    [SqlFact]
    public async Task Production_https_non_loopback_host_sets_hsts_in_the_actual_pipeline()
    {
        using var factory = fixture.Factory.WithWebHostBuilder(builder => builder
            .UseEnvironment("Production")
            .UseSetting("AllowedHosts", "audit.example.test"));
        using var client = Client(factory);

        client.BaseAddress = new Uri("https://audit.example.test");

        using var response = await client.GetAsync("/");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.Contains("Strict-Transport-Security"));
        Assert.True(response.Headers.Contains("Content-Security-Policy"));
    }

    [SqlFact]
    public async Task Wrong_issuer_audience_and_algorithm_are_rejected_without_weakening_valid_sessions()
    {
        using var factory = NewFactory();
        using var admin = await Login(factory);
        using var raw = factory.CreateClient(new()
        {
            BaseAddress = new Uri("https://localhost"),
            HandleCookies = false,
            AllowAutoRedirect = false
        });

        var settings = factory.Services.GetRequiredService<IOptions<JwtSettings>>().Value;
        await using var db = fixture.NewContext();
        var user = await db.Users.AsNoTracking().SingleAsync(value => value.Email == fixture.AdminEmail);
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.SigningKey));

        foreach (var variant in new[] { "issuer", "audience", "algorithm" })
        {
            var token = new JwtSecurityToken(
                variant == "issuer" ? "untrusted" : settings.Issuer,
                variant == "audience" ? "untrusted" : settings.Audience,
                [new("sub", user.Id), new("stamp", user.SecurityStamp!)],
                DateTime.UtcNow.AddSeconds(-1),
                DateTime.UtcNow.AddMinutes(1),
                new SigningCredentials(key, variant == "algorithm"
                    ? SecurityAlgorithms.HmacSha384
                    : SecurityAlgorithms.HmacSha256));

            raw.DefaultRequestHeaders.Remove("Cookie");
            raw.DefaultRequestHeaders.Add("Cookie", $"{SessionCookie.Name}={new JwtSecurityTokenHandler().WriteToken(token)}");

            using var response = await raw.GetAsync("/api/auth/me");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/auth/me")).StatusCode);
    }

    [SqlFact]
    public async Task Changing_a_role_revokes_old_claims_and_new_login_receives_the_new_permissions()
    {
        using var factory = NewFactory();
        using var admin = await Login(factory);
        var email = $"role-{Guid.NewGuid():N}@example.test";
        var account = await Post<UserDto>(admin, "/api/users", new UserInput(
            "Conta fictícia", email, fixture.Password, Roles.Technician, null));
        using var oldSession = await Login(factory, email);

        Assert.Equal(HttpStatusCode.Forbidden, (await oldSession.GetAsync("/api/users")).StatusCode);

        var latest = Assert.Single((await Read<Page<UserDto>>(await admin.GetAsync(
            $"/api/users?search={Uri.EscapeDataString(email)}"))).Items);
        using var updated = await admin.PutAsJsonAsync($"/api/users/{account.Id}", new UserUpdate(
            latest.Name, Roles.Administrator, true, null, latest.Version));

        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await oldSession.GetAsync("/api/auth/me")).StatusCode);

        using var renewed = await Login(factory, email);

        Assert.Equal(HttpStatusCode.OK, (await renewed.GetAsync("/api/users")).StatusCode);
    }

    [SqlFact]
    public async Task Missing_csrf_blocks_valid_post_and_put_requests_before_they_change_data()
    {
        using var factory = NewFactory();
        using var client = Client(factory, csrf: false);
        var csrf = await client.GetFromJsonAsync<JsonElement>("/api/auth/csrf");
        client.DefaultRequestHeaders.Add(SessionCookie.AntiforgeryHeader, csrf.GetProperty("requestToken").GetString());
        using var login = await client.PostAsJsonAsync("/api/auth/login",
            new LoginInput(fixture.AdminEmail, fixture.Password));

        login.EnsureSuccessStatusCode();

        client.DefaultRequestHeaders.Remove(SessionCookie.AntiforgeryHeader);
        csrf = await client.GetFromJsonAsync<JsonElement>("/api/auth/csrf");
        client.DefaultRequestHeaders.Add(SessionCookie.AntiforgeryHeader, csrf.GetProperty("requestToken").GetString());
        var name = $"CSRF-{Guid.NewGuid():N}";
        var category = await Post<DirectoryDto>(client, "/api/categories", new DirectoryInput(name, null, true, null));
        client.DefaultRequestHeaders.Remove(SessionCookie.AntiforgeryHeader);

        using var post = await client.PostAsJsonAsync("/api/categories", new DirectoryInput(name + "-new", null, true, null));
        using var put = await client.PutAsJsonAsync($"/api/categories/{category.Id}",
            new DirectoryInput(name + "-changed", null, true, category.Version));

        Assert.Equal(HttpStatusCode.BadRequest, post.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, put.StatusCode);

        await using var db = fixture.NewContext();

        Assert.Equal(name, (await db.Categories.SingleAsync(value => value.Id == category.Id)).Name);
        Assert.False(await db.Categories.AnyAsync(value => value.Name == name + "-new"));
    }

    private sealed class FailingHistory : IHistoryRepository
    {
        public Task<DashboardDto> DashboardAsync(CancellationToken ct) =>
            throw new InvalidOperationException("AUDIT_PRIVATE_CANARY");

        public Task<Page<MovementDto>> MovementsAsync(PageQuery q, Guid? asset, Guid? scope, CancellationToken ct) =>
            throw new NotSupportedException();

        public Task<Page<MaintenanceDto>> MaintenancesAsync(
            PageQuery q,
            Guid? asset,
            bool open,
            CancellationToken ct) => throw new NotSupportedException();

        public Task<Maintenance?> MaintenanceAsync(Guid id, CancellationToken ct) => throw new NotSupportedException();

        public Task<Page<AuditDto>> AuditAsync(PageQuery q, CancellationToken ct) =>
            throw new NotSupportedException();
    }

    private sealed class ErrorRecorder : ILoggerProvider, ILogger
    {
        public ConcurrentBag<int> SqlErrors { get; } = [];
        public ConcurrentBag<string> Types { get; } = [];

        public ILogger CreateLogger(string categoryName) => this;

        public bool IsEnabled(LogLevel level) => level >= LogLevel.Error;

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public void Dispose()
        {
        }

        public void Log<TState>(
            LogLevel level,
            EventId id,
            TState state,
            Exception? error,
            Func<TState, Exception?, string> formatter)
        {
            for (var cause = error; cause != null; cause = cause.InnerException)
            {
                Types.Add(cause.GetType().Name);

                if (cause is SqlException sql)
                    SqlErrors.Add(sql.Number);
            }
        }
    }
}
