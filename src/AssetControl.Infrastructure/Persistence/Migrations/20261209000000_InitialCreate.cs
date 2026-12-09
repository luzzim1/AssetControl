using System.Text.RegularExpressions;
using AssetControl.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
namespace AssetControl.Infrastructure.Persistence.Migrations;

// SQL generated from the EF model. EF executes every batch inside the migration transaction.
[DbContext(typeof(AppDbContext))]
[Migration("20261209000000_InitialCreate")]
public sealed partial class InitialCreate : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        using var stream = typeof(InitialCreate).Assembly.GetManifestResourceStream("AssetControl.Infrastructure.Persistence.Migrations.InitialSchema.sql")
            ?? throw new InvalidOperationException("Initial schema resource missing.");
        using var reader = new StreamReader(stream);
        foreach (var batch in Regex.Split(reader.ReadToEnd(), @"^GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase))
            if (!string.IsNullOrWhiteSpace(batch))
                migrationBuilder.Sql(batch);
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        foreach (var table in new[] { "Movements", "Assignments", "Maintenances", "AspNetUserTokens", "AspNetUserRoles", "AspNetUserLogins", "AspNetUserClaims", "AspNetRoleClaims", "Assets", "AspNetUsers", "Employees", "Categories", "Departments", "AspNetRoles", "AuditLogs" })
            migrationBuilder.DropTable(table);
    }
}
