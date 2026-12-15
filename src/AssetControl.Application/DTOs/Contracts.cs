using System.ComponentModel.DataAnnotations;
using AssetControl.Domain.Enums;

namespace AssetControl.Application.DTOs;

public sealed record Page<T>(
    IReadOnlyList<T> Items,
    int Total,
    int PageNumber,
    int PageSize);

public sealed class PageQuery
{
    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 12;

    [StringLength(160)]
    public string? Search { get; set; }
    public Guid? CategoryId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? EmployeeId { get; set; }
    public AssetStatus? Status { get; set; }
    public bool? IsActive { get; set; }

    public void Validate()
    {
        if (Page < 1
            || Page > 1000000
            || PageSize is < 1 or > 100
            || Search?.Length > 160
            || (Status.HasValue && !Enum.IsDefined(Status.Value)))
            throw new Domain.Exceptions.BusinessException("Paginação ou filtros inválidos.");
    }
}

public sealed record AssetInput(
    [Required, StringLength(160)] string Name,
    [Required, StringLength(60)] string Code,
    [StringLength(100)] string? SerialNumber,
    Guid CategoryId,
    Guid DepartmentId,
    [Required, StringLength(100)] string Manufacturer,
    [Required, StringLength(100)] string Model,
    DateOnly AcquiredOn,
    decimal AcquisitionCost,
    [StringLength(2000)] string? Description,
    string? Version);

public sealed record AssetDto(
    Guid Id,
    string Name,
    string Code,
    string? SerialNumber,
    string Category,
    Guid CategoryId,
    string Department,
    Guid DepartmentId,
    string Manufacturer,
    string Model,
    DateOnly AcquiredOn,
    decimal AcquisitionCost,
    string? Description,
    AssetStatus Status,
    string? Employee,
    Guid? EmployeeId,
    DateTimeOffset CreatedAt,
    string Version);

public sealed record DirectoryInput(
    [Required, StringLength(160)] string Name,
    [StringLength(2000)] string? Description,
    bool IsActive,
    string? Version);

public sealed record DirectoryDto(
    Guid Id,
    string Name,
    string? Description,
    bool IsActive,
    string Version);

public sealed record EmployeeInput(
    [Required, StringLength(160)] string Name,
    [Required, EmailAddress, StringLength(254)] string Email,
    [Required, StringLength(50)] string Registration,
    [Required, StringLength(160)] string JobTitle,
    Guid DepartmentId,
    bool IsActive,
    string? Version);

public sealed record EmployeeDto(
    Guid Id,
    string Name,
    string Email,
    string Registration,
    string JobTitle,
    Guid DepartmentId,
    string Department,
    bool IsActive,
    string Version);

public sealed record AssetOperation(
    [Required] string Version,
    Guid? EmployeeId,
    Guid? DepartmentId,
    [StringLength(2000)] string? Notes);

public sealed record MaintenanceInput(
    Guid AssetId,
    [Required] string Version,
    [Required, StringLength(2000)] string Problem,
    MaintenanceType Type,
    [Required, StringLength(160)] string Technician);

public sealed record MaintenanceCompletion(
    [Required] string Version,
    decimal Cost,
    DateTimeOffset FinishedAt,
    [StringLength(2000)] string? Notes);

public sealed record MaintenanceDto(
    Guid Id,
    Guid AssetId,
    string Asset,
    string AssetCode,
    string Problem,
    string Technician,
    MaintenanceType Type,
    MaintenanceStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? FinishedAt,
    decimal Cost,
    string? Notes,
    string AssetVersion);

public sealed record MovementDto(
    Guid Id,
    Guid AssetId,
    string Asset,
    string AssetCode,
    MovementType Type,
    string Actor,
    string? Employee,
    string? FromDepartment,
    string ToDepartment,
    string? Notes,
    DateTimeOffset CreatedAt);

public sealed record AuditDto(
    Guid Id,
    string Actor,
    string Operation,
    string Entity,
    string RecordId,
    DateTimeOffset CreatedAt);

public sealed record Distribution(string Name, int Count);

public sealed record DashboardDto(
    int Total,
    int Available,
    int InUse,
    int InMaintenance,
    int Retired,
    decimal AcquisitionValue,
    IReadOnlyList<Distribution> Categories,
    IReadOnlyList<Distribution> Departments,
    IReadOnlyList<MovementDto> RecentMovements,
    IReadOnlyList<MaintenanceDto> OpenMaintenances);

public sealed record LoginInput(
    [Required, EmailAddress, StringLength(254)] string Email,
    [Required, StringLength(128)] string Password);

public sealed record PasswordInput(
    [Required] string CurrentPassword,
    [Required, StringLength(128, MinimumLength = 12)] string NewPassword);

public sealed record UserInput(
    [Required, StringLength(160)] string Name,
    [Required, EmailAddress, StringLength(254)] string Email,
    [Required, StringLength(128, MinimumLength = 12)] string Password,
    [Required] string Role,
    Guid? EmployeeId);

public sealed record UserUpdate(
    [Required, StringLength(160)] string Name,
    [Required] string Role,
    bool IsActive,
    Guid? EmployeeId,
    [Required] string Version);

public sealed record UserDto(
    string Id,
    string Name,
    string Email,
    string Role,
    bool IsActive,
    Guid? EmployeeId,
    string Version);

public sealed record LoginResult(string AccessToken, DateTimeOffset ExpiresAt, UserDto User);
