using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using AssetControl.Application.DTOs;
using AssetControl.Application.Interfaces.Services;
using AssetControl.Domain.Common;
using AssetControl.Domain.Exceptions;
using AssetControl.Infrastructure.Authentication;
using AssetControl.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace AssetControl.Infrastructure.Identity;

public sealed class IdentityGateway(
    UserManager<ApplicationUser> users,
    AppDbContext db,
    ICurrentUser current,
    IOptions<JwtSettings> jwt) : IIdentityGateway
{
    public async Task<LoginResult> LoginAsync(LoginInput input, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var user = await users.FindByEmailAsync(input.Email);

        if (user == null)
        {
            _ = users.PasswordHasher.HashPassword(new ApplicationUser(), Guid.NewGuid().ToString());
            throw new UnauthorizedAccessException("E-mail ou senha inválidos.");
        }
        if (!user.IsActive || await users.IsLockedOutAsync(user))
            throw new UnauthorizedAccessException("E-mail ou senha inválidos.");

        if (!await users.CheckPasswordAsync(user, input.Password))
        {
            await users.AccessFailedAsync(user);
            throw new UnauthorizedAccessException("E-mail ou senha inválidos.");
        }
        await users.ResetAccessFailedCountAsync(user);

        var role = (await users.GetRolesAsync(user)).Single();
        var expires = DateTimeOffset.UtcNow.AddMinutes(JwtSettings.LifetimeMinutes);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(ClaimTypes.Name, user.Name),
            new(ClaimTypes.Role, role),
            new("stamp", user.SecurityStamp!),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        if (user.EmployeeId.HasValue)
            claims.Add(new("employeeId", user.EmployeeId.Value.ToString()));

        var token = new JwtSecurityToken(
            jwt.Value.Issuer,
            jwt.Value.Audience,
            claims,
            DateTime.UtcNow,
            expires.UtcDateTime,
            new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Value.SigningKey)),
                SecurityAlgorithms.HmacSha256));

        await db.SaveAuditedAsync(
            user.Id,
            "Login",
            "User",
            user.Id,
            ct);

        return new(new JwtSecurityTokenHandler().WriteToken(token), expires, ToDto(user, role));
    }

    public async Task<UserDto> MeAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var user = await GetCurrent();

        return ToDto(user, (await users.GetRolesAsync(user)).Single());
    }

    public async Task LogoutAsync(CancellationToken ct)
    {
        var user = await GetCurrent();
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        Check(await users.UpdateSecurityStampAsync(user));

        await db.SaveAuditedAsync(
            user.Id,
            "Logout",
            "User",
            user.Id,
            ct);
        await tx.CommitAsync(ct);
    }

    public async Task ChangePasswordAsync(PasswordInput input, CancellationToken ct)
    {
        var user = await GetCurrent();
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        Check(await users.ChangePasswordAsync(user, input.CurrentPassword, input.NewPassword));

        await db.SaveAuditedAsync(
            user.Id,
            "ChangePassword",
            "User",
            user.Id,
            ct);
        await tx.CommitAsync(ct);
    }

    public async Task<Page<UserDto>> ListAsync(PageQuery q, CancellationToken ct)
    {
        var rows = db.Users.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(q.Search))
            rows = rows.Where(u => u.Name.Contains(q.Search) || u.Email!.Contains(q.Search));

        return new(
            await rows.OrderBy(u => u.Name)
                .ThenBy(u => u.Id)
                .Skip((q.Page - 1) * q.PageSize)
                .Take(q.PageSize)
                .Select(u => new UserDto(
                    u.Id,
                    u.Name,
                    u.Email!,
                    db.Roles.Where(r => db.UserRoles.Any(ur => ur.UserId == u.Id && ur.RoleId == r.Id))
                        .Select(r => r.Name!)
                        .First(),
                    u.IsActive,
                    u.EmployeeId,
                    u.ConcurrencyStamp!))
                .ToListAsync(ct),
            await rows.CountAsync(ct),
            q.Page,
            q.PageSize);
    }

    public async Task<UserDto> CreateAsync(UserInput input, CancellationToken ct)
    {
        await ValidateEmployee(input.EmployeeId, ct);

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var user = new ApplicationUser
        {
            UserName = input.Email.Trim(),
            Email = input.Email.Trim(),
            Name = Guard.Text(input.Name, "Nome"),
            EmployeeId = input.EmployeeId
        };

        Check(await users.CreateAsync(user, input.Password));
        Check(await users.AddToRoleAsync(user, input.Role));

        await db.SaveAuditedAsync(
            current.Id,
            "Create",
            "User",
            user.Id,
            ct);
        await tx.CommitAsync(ct);

        return ToDto(user, input.Role);
    }

    public async Task<UserDto> UpdateAsync(string id, UserUpdate input, CancellationToken ct)
    {
        var user = await users.FindByIdAsync(id) ?? throw new NotFoundException();

        if (user.ConcurrencyStamp != input.Version)
            throw new ConflictException("Usuário alterado por outra operação.");

        await ValidateEmployee(input.EmployeeId, ct);

        await using var tx = await db.Database.BeginTransactionAsync(ct);

        user.Name = Guard.Text(input.Name, "Nome");
        user.IsActive = input.IsActive;
        user.EmployeeId = input.EmployeeId;
        Check(await users.UpdateAsync(user));
        Check(await users.RemoveFromRolesAsync(user, await users.GetRolesAsync(user)));
        Check(await users.AddToRoleAsync(user, input.Role));
        Check(await users.UpdateSecurityStampAsync(user));

        await db.SaveAuditedAsync(
            current.Id,
            "UpdateAccess",
            "User",
            id,
            ct);
        await tx.CommitAsync(ct);

        return ToDto(user, input.Role);
    }

    private async Task ValidateEmployee(Guid? id, CancellationToken ct)
    {
        if (id.HasValue && !await db.Employees.AnyAsync(e => e.Id == id && e.IsActive, ct))
            throw new BusinessException("Colaborador inexistente ou inativo.");
    }

    private async Task<ApplicationUser> GetCurrent() =>
        await users.FindByIdAsync(current.Id) ?? throw new UnauthorizedAccessException();

    private static UserDto ToDto(ApplicationUser u, string role) =>
        new(
            u.Id,
            u.Name,
            u.Email!,
            role,
            u.IsActive,
            u.EmployeeId,
            u.ConcurrencyStamp!);

    internal static void Check(IdentityResult result)
    {
        if (result.Succeeded)
            return;
        if (result.Errors.Any(e => e.Code == "ConcurrencyFailure"))
            throw new ConflictException("Usuário alterado por outra operação.");

        throw new BusinessException(string.Join(" ", result.Errors.Select(e => e.Description)));
    }
}
