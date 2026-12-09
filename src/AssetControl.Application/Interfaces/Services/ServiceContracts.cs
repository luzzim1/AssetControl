using AssetControl.Application.DTOs;
namespace AssetControl.Application.Interfaces.Services;

public static class Roles
{
    public const string Administrator = "Administrator", Technician = "Technician", Employee = "Employee";
    public const string Managers = Administrator + "," + Technician;
    public static bool IsValid(string role) => role is Administrator or Technician or Employee;
}
public interface ICurrentUser
{
    string Id
    {
        get;
    }
    string Role
    {
        get;
    }
    Guid? EmployeeId
    {
        get;
    }
}
public interface IAuthService
{
    Task<LoginResult> LoginAsync(LoginInput input, CancellationToken ct);
    Task<UserDto> MeAsync(CancellationToken ct);
    Task LogoutAsync(CancellationToken ct);
    Task ChangePasswordAsync(PasswordInput input, CancellationToken ct);
    Task<Page<UserDto>> ListAsync(PageQuery query, CancellationToken ct);
    Task<UserDto> CreateAsync(UserInput input, CancellationToken ct);
    Task<UserDto> UpdateAsync(string id, UserUpdate input, CancellationToken ct);
}
public interface IIdentityGateway : IAuthService
{
}
