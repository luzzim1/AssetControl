using System.Security.Cryptography;
using AssetControl.Infrastructure.Identity;
using AssetControl.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Mvc.Testing.Handlers;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AssetControl.IntegrationTests;

public sealed class SqlFactAttribute : FactAttribute
{
    public SqlFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ASSETCONTROL_TEST_SQL")))
            Skip = "Set ASSETCONTROL_TEST_SQL to a SQL Server connection; tests always create a unique disposable database.";
    }
}

public sealed class SqlServerFixture : IAsyncLifetime
{
    public string DatabaseName { get; } = $"AssetControl_Tests_{Guid.NewGuid():N}";
    public string Connection { get; private set; } = "";
    public string AdminEmail { get; } = "admin@assetcontrol.test";
    public string Password { get; } = $"Ac!{Convert.ToHexString(RandomNumberGenerator.GetBytes(20))}z";
    public WebApplicationFactory<Program> Factory { get; private set; } = null!;
    public HttpClient Client { get; private set; } = null!;
    private bool created;

    public HttpClient CreateClient() => Factory.CreateDefaultClient(
        new Uri("https://localhost"),
        new AntiforgeryHandler(),
        new CookieContainerHandler());

    public async Task InitializeAsync()
    {
        var source = Environment.GetEnvironmentVariable("ASSETCONTROL_TEST_SQL");

        if (string.IsNullOrWhiteSpace(source))
            return;

        var connection = new SqlConnectionStringBuilder(source) { InitialCatalog = DatabaseName };

        Connection = connection.ConnectionString;
        Factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:Default", Connection);
            builder.UseSetting("Jwt:SigningKey", Convert.ToBase64String(RandomNumberGenerator.GetBytes(48)));
        });

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        if (await db.Database.CanConnectAsync())
            throw new InvalidOperationException("Refusing to reuse an existing database.");

        await db.Database.MigrateAsync();
        created = true;
        await scope.ServiceProvider.GetRequiredService<AdminProvisioner>().ProvisionAsync(
            AdminEmail,
            Password,
            "Administrador de testes",
            default);
        Client = Factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });
    }

    public AppDbContext NewContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(Connection).Options);

    public async Task DisposeAsync()
    {
        Client?.Dispose();
        if (Factory != null)
            await Factory.DisposeAsync();
        if (created && DatabaseName.StartsWith("AssetControl_Tests_", StringComparison.Ordinal))
        {
            await using var db = NewContext();

            await db.Database.EnsureDeletedAsync();
        }
    }
}

[CollectionDefinition("SQL Server")]
public sealed class SqlCollection : ICollectionFixture<SqlServerFixture>;
