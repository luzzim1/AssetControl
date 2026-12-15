using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using AssetControl.API.Authentication;
using AssetControl.Application.DTOs;
using AssetControl.Application.Interfaces.Services;
using AssetControl.Domain.Entities;
using AssetControl.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace AssetControl.IntegrationTests;

[Collection("SQL Server")]
public sealed class ApiWorkflowTests(SqlServerFixture fixture)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters =
        {
            new JsonStringEnumConverter()
        }
    };

    private async Task<HttpClient> Login(string? email = null, string? password = null)
    {
        var client = fixture.CreateClient();
        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginInput(email ?? fixture.AdminEmail, password ?? fixture.Password));

        response.EnsureSuccessStatusCode();

        var result = (await response.Content.ReadFromJsonAsync<SessionResponse>(Json))!;

        Assert.NotNull(result.User);

        return client;
    }

    private static async Task<T> Read<T>(HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<T>(Json))!;
    }

    private static async Task<T> Post<T>(HttpClient client, string route, object body)
    {
        var response = await client.PostAsJsonAsync(route, body, Json);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        return await Read<T>(response);
    }

    private async Task<(AssetDto Asset, EmployeeDto Employee, DirectoryDto Department)> Setup(HttpClient client)
    {
        var key = Guid.NewGuid().ToString("N");
        var category = await Post<DirectoryDto>(
            client,
            "/api/categories",
            new DirectoryInput($"Notebook {key}", null, true, null));
        var department = await Post<DirectoryDto>(
            client,
            "/api/departments",
            new DirectoryInput($"TI {key}", null, true, null));
        var employee = await Post<EmployeeDto>(
            client,
            "/api/employees",
            new EmployeeInput(
                "Pessoa de teste",
                $"p-{key}@empresa.test",
                key,
                "Analista",
                department.Id,
                true,
                null));
        var asset = await Post<AssetDto>(
            client,
            "/api/assets",
            new AssetInput(
                "Notebook de teste",
                $"PAT-{key}",
                $"SN-{key}",
                category.Id,
                department.Id,
                "Dell",
                "Latitude",
                DateOnly.FromDateTime(DateTime.UtcNow),
                2000,
                null,
                null));

        return (asset, employee, department);
    }

    private static Task<AssetDto> GetAsset(HttpClient client, Guid id) => Get<AssetDto>(client, $"/api/assets/{id}");

    private static async Task<T> Get<T>(HttpClient client, string path) => await Read<T>(await client.GetAsync(path));

    [SqlFact]
    public async Task Complete_workflow_persists_real_dashboard_history_and_audit()
    {
        using var client = await Login();

        var (asset, employee, _) = await Setup(client);

        var assign = await client.PostAsJsonAsync(
            $"/api/assets/{asset.Id}/assignments",
            new AssetOperation(asset.Version, employee.Id, null, "Entrega"),
            Json);

        Assert.Equal(HttpStatusCode.NoContent, assign.StatusCode);

        asset = await GetAsset(client, asset.Id);

        Assert.Equal(AssetStatus.InUse, asset.Status);

        var duplicate = await client.PostAsJsonAsync(
            $"/api/assets/{asset.Id}/assignments",
            new AssetOperation(asset.Version, employee.Id, null, null),
            Json);

        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);

        var maintenanceResponse = await client.PostAsJsonAsync(
            "/api/maintenances",
            new MaintenanceInput(
                asset.Id,
                asset.Version,
                "Troca de teclado",
                MaintenanceType.Corrective,
                "Técnico"),
            Json);

        Assert.Equal(HttpStatusCode.Created, maintenanceResponse.StatusCode);

        var maintenanceId = (await maintenanceResponse.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("id")
            .GetGuid();

        asset = await GetAsset(client, asset.Id);

        Assert.Equal(AssetStatus.InMaintenance, asset.Status);

        var completion = await client.PostAsJsonAsync(
            $"/api/maintenances/{maintenanceId}/complete",
            new MaintenanceCompletion(asset.Version, 50, DateTimeOffset.UtcNow, "Concluído"),
            Json);

        Assert.Equal(HttpStatusCode.NoContent, completion.StatusCode);

        asset = await GetAsset(client, asset.Id);

        Assert.Equal(AssetStatus.InUse, asset.Status);

        var returned = await client.PostAsJsonAsync(
            $"/api/assets/{asset.Id}/returns",
            new AssetOperation(asset.Version, null, null, "Devolução"),
            Json);

        Assert.Equal(HttpStatusCode.NoContent, returned.StatusCode);

        asset = await GetAsset(client, asset.Id);

        Assert.Equal(AssetStatus.Available, asset.Status);

        var history = await Get<Page<MovementDto>>(client, $"/api/assets/{asset.Id}/movements");

        Assert.Equal(2, history.Total);

        var dashboard = await Get<DashboardDto>(client, "/api/dashboard");

        Assert.True(dashboard.Total >= 1);
        Assert.True(dashboard.Available >= 1);

        var audit = await Get<Page<AuditDto>>(client, $"/api/audit-logs?search={asset.Id}");

        Assert.True(audit.Total >= 4);

        await using var db = fixture.NewContext();

        Assert.NotNull((await db.Assignments.SingleAsync(x => x.AssetId == asset.Id)).ReturnedAt);
        Assert.Equal(50, (await db.Maintenances.SingleAsync(x => x.Id == maintenanceId)).Cost);
    }

    [SqlFact]
    public async Task Concurrent_assignment_requests_have_exactly_one_winner()
    {
        using var client = await Login();

        var (asset, employee, _) = await Setup(client);

        var results = await Task.WhenAll(
            Enumerable.Range(0, 2)
                .Select(_ => client.PostAsJsonAsync(
                    $"/api/assets/{asset.Id}/assignments",
                    new AssetOperation(asset.Version, employee.Id, null, null),
                    Json)));

        Assert.Single(results, x => x.StatusCode == HttpStatusCode.NoContent);
        Assert.Single(results, x => x.StatusCode == HttpStatusCode.Conflict);

        await using var db = fixture.NewContext();

        Assert.Equal(1, await db.Assignments.CountAsync(x => x.AssetId == asset.Id && x.ReturnedAt == null));
        Assert.Equal(1, await db.Movements.CountAsync(x => x.AssetId == asset.Id));
    }

    [SqlFact]
    public async Task Unique_constraints_and_rowversion_are_enforced_by_sql_server()
    {
        using var client = await Login();

        var (asset, employee, department) = await Setup(client);

        await using (var db = fixture.NewContext())
        {
            db.Assets.Add(new Asset(
                    "Duplicate code",
                    asset.Code,
                    null,
                    asset.CategoryId,
                    department.Id,
                    "Dell",
                    "Model",
                    asset.AcquiredOn,
                    1,
                    null));

            await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        }

        await using (var db = fixture.NewContext())
        {
            db.Assignments.AddRange(new Assignment(asset.Id, employee.Id), new Assignment(asset.Id, employee.Id));

            await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        }

        await using (var db = fixture.NewContext())
        {
            Assert.Equal(0, await db.Assignments.CountAsync(x => x.AssetId == asset.Id));
        }

        await using (var db = fixture.NewContext())
        {
            db.Maintenances.AddRange(
                new Maintenance(asset.Id, "A", MaintenanceType.Corrective, "T"),
                new Maintenance(asset.Id, "B", MaintenanceType.Corrective, "T"));

            await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        }

        await using var first = fixture.NewContext();
        await using var second = fixture.NewContext();
        var a = await first.Assets.SingleAsync(x => x.Id == asset.Id);
        var b = await second.Assets.SingleAsync(x => x.Id == asset.Id);

        a.Update(
            "Primeiro",
            a.Code,
            a.SerialNumber,
            a.CategoryId,
            a.DepartmentId,
            a.Manufacturer,
            a.Model,
            a.AcquiredOn,
            2,
            null);
        b.Update(
            "Segundo",
            b.Code,
            b.SerialNumber,
            b.CategoryId,
            b.DepartmentId,
            b.Manufacturer,
            b.Model,
            b.AcquiredOn,
            3,
            null);

        await first.SaveChangesAsync();

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => second.SaveChangesAsync());
    }

    [SqlFact]
    public async Task Employee_resource_scope_roles_and_revocation_are_enforced()
    {
        using var admin = await Login();

        var (asset, employee, _) = await Setup(admin);

        var email = $"collaborator-{Guid.NewGuid():N}@empresa.test";

        await Post<UserDto>(
            admin,
            "/api/users",
            new UserInput(
                "Colaborador",
                email,
                fixture.Password,
                Roles.Employee,
                employee.Id));

        using var collaborator = await Login(email);

        Assert.Equal(HttpStatusCode.Forbidden, (await collaborator.GetAsync("/api/users")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await collaborator.GetAsync("/api/audit-logs")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await collaborator.GetAsync($"/api/assets/{asset.Id}")).StatusCode);
        Assert.Empty((await Get<Page<AssetDto>>(collaborator, "/api/assets")).Items);

        await admin.PostAsJsonAsync(
            $"/api/assets/{asset.Id}/assignments",
            new AssetOperation(asset.Version, employee.Id, null, null),
            Json);

        Assert.Equal(HttpStatusCode.OK, (await collaborator.GetAsync($"/api/assets/{asset.Id}")).StatusCode);
        Assert.Single((await Get<Page<AssetDto>>(collaborator, "/api/assets")).Items);
        Assert.Equal(HttpStatusCode.NoContent, (await collaborator.PostAsync("/api/auth/logout", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await collaborator.GetAsync("/api/auth/me")).StatusCode);
    }

    [SqlFact]
    public async Task Anonymous_and_invalid_requests_return_correct_statuses()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await fixture.Client.GetAsync("/api/assets")).StatusCode);

        using var client = await Login();

        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/assets?pageSize=101")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/assets/{Guid.NewGuid()}")).StatusCode);

        var response = await client.PostAsJsonAsync("/api/assets", new
        {
            name = ""
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.DoesNotContain("stackTrace", await response.Content.ReadAsStringAsync());
    }

    [SqlFact]
    public async Task Password_change_and_deactivation_revoke_existing_sessions()
    {
        using var admin = await Login();
        var email = $"technician-{Guid.NewGuid():N}@empresa.test";
        var created = await Post<UserDto>(
            admin,
            "/api/users",
            new UserInput(
                "Técnico",
                email,
                fixture.Password,
                Roles.Technician,
                null));
        using var first = await Login(email);
        using var second = await Login(email);
        var newPassword = fixture.Password + "!";

        var changed = await first.PutAsJsonAsync(
            "/api/auth/password",
            new PasswordInput(fixture.Password, newPassword));

        Assert.Equal(HttpStatusCode.NoContent, changed.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await second.GetAsync("/api/auth/me")).StatusCode);

        using var renewed = await Login(email, newPassword);
        var latest = Assert.Single(
            (await Get<Page<UserDto>>(admin, $"/api/users?search={Uri.EscapeDataString(email)}")).Items);

        var deactivated = await admin.PutAsJsonAsync(
            $"/api/users/{created.Id}",
            new UserUpdate(
                latest.Name,
                latest.Role,
                false,
                null,
                latest.Version));

        Assert.Equal(HttpStatusCode.OK, deactivated.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await renewed.GetAsync("/api/auth/me")).StatusCode);
    }
}
