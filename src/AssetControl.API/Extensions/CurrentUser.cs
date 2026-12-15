using System.Security.Claims;
using AssetControl.Application.Interfaces.Services;

namespace AssetControl.API.Extensions;

public sealed class CurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public string Id => accessor.HttpContext?.User.FindFirstValue("sub") ?? "anonymous";
    public string Role => accessor.HttpContext?.User.FindFirstValue(ClaimTypes.Role) ?? "";
    public Guid? EmployeeId =>
        Guid.TryParse(accessor.HttpContext?.User.FindFirstValue("employeeId"), out var id) ? id : null;
}
