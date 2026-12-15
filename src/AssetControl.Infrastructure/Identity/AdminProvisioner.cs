using System.Data;
using AssetControl.Application.Interfaces.Services;
using AssetControl.Domain.Common;
using AssetControl.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AssetControl.Infrastructure.Identity;

public sealed class AdminProvisioner(
    AppDbContext db,
    UserManager<ApplicationUser> users,
    RoleManager<IdentityRole> roles)
{
    public async Task ProvisionAsync(
        string email,
        string password,
        string name,
        CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

        if (await db.UserRoles.AnyAsync(ur => db.Roles.Any(r => r.Id == ur.RoleId && r.Name == Roles.Administrator), ct))
            throw new InvalidOperationException("An administrator already exists. Use the administration UI.");

        foreach (var role in new[] { Roles.Administrator, Roles.Technician, Roles.Employee })
            if (!await roles.RoleExistsAsync(role))
                IdentityGateway.Check(await roles.CreateAsync(new IdentityRole(role)));

        var user = new ApplicationUser { Email = email, UserName = email, Name = Guard.Text(name, "Nome") };

        IdentityGateway.Check(await users.CreateAsync(user, password));
        IdentityGateway.Check(await users.AddToRoleAsync(user, Roles.Administrator));

        await db.SaveAuditedAsync(
            user.Id,
            "ProvisionAdministrator",
            "User",
            user.Id,
            ct);
        await tx.CommitAsync(ct);
    }
}
