using Microsoft.AspNetCore.Identity;
namespace AssetControl.Infrastructure.Identity;

public sealed class ApplicationUser : IdentityUser
{
    public string Name { get; set; } = "";
    public bool IsActive { get; set; } = true;
    public Guid? EmployeeId
    {
        get; set;
    }
}
