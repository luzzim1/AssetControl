using AssetControl.Application.DTOs;
using AssetControl.Application.Interfaces.Services;
using AssetControl.Domain.Exceptions;

namespace AssetControl.Application.Services;

public sealed class AuthService(IIdentityGateway identity, ICurrentUser user) : IAuthService
{
    private void RequireAdmin()
    {
        if (user.Role != Roles.Administrator)
            throw new ForbiddenException();
    }

    public Task<LoginResult> LoginAsync(LoginInput input, CancellationToken ct) => identity.LoginAsync(input, ct);

    public Task<UserDto> MeAsync(CancellationToken ct) => identity.MeAsync(ct);

    public Task LogoutAsync(CancellationToken ct) => identity.LogoutAsync(ct);

    public Task ChangePasswordAsync(PasswordInput input, CancellationToken ct) =>
        identity.ChangePasswordAsync(input, ct);

    public Task<Page<UserDto>> ListAsync(PageQuery query, CancellationToken ct)
    {
        RequireAdmin();
        query.Validate();

        return identity.ListAsync(query, ct);
    }

    public Task<UserDto> CreateAsync(UserInput input, CancellationToken ct)
    {
        RequireAdmin();
        ValidateRole(input.Role, input.EmployeeId);

        return identity.CreateAsync(input, ct);
    }

    public Task<UserDto> UpdateAsync(string id, UserUpdate input, CancellationToken ct)
    {
        RequireAdmin();
        ValidateRole(input.Role, input.EmployeeId);
        if (id == user.Id)
            throw new BusinessException("Não altere o próprio acesso administrativo.");

        return identity.UpdateAsync(id, input, ct);
    }

    private static void ValidateRole(string role, Guid? employee)
    {
        if (!Roles.IsValid(role))
            throw new BusinessException("Perfil inválido.");
        if (role == Roles.Employee && !employee.HasValue)
            throw new BusinessException("Vincule o colaborador ao usuário.");
    }
}
