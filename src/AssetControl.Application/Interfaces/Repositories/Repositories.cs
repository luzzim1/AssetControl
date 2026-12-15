using AssetControl.Application.DTOs;
using AssetControl.Domain.Entities;

namespace AssetControl.Application.Interfaces.Repositories;

public interface IAssetRepository
{
    Task<Asset?> FindAsync(Guid id, CancellationToken ct);

    Task<Page<AssetDto>> ListAsync(PageQuery query, Guid? employeeScope, CancellationToken ct);

    Task<AssetDto?> DetailAsync(Guid id, Guid? employeeScope, CancellationToken ct);

    void Add(Asset asset);

    Task SaveAsync(
        string actor,
        string operation,
        string entity,
        Guid id,
        CancellationToken ct);
}

public interface IDirectoryRepository
{
    Task<Category?> CategoryAsync(Guid id, CancellationToken ct);

    Task<Department?> DepartmentAsync(Guid id, CancellationToken ct);

    Task<Employee?> EmployeeAsync(Guid id, CancellationToken ct);

    Task<Page<DirectoryDto>> CategoriesAsync(PageQuery query, CancellationToken ct);

    Task<Page<DirectoryDto>> DepartmentsAsync(PageQuery query, CancellationToken ct);

    Task<Page<EmployeeDto>> EmployeesAsync(PageQuery query, CancellationToken ct);

    void AddCategory(Category entity);

    void AddDepartment(Department entity);

    void AddEmployee(Employee entity);

    Task SaveAsync(
        string actor,
        string operation,
        string entity,
        Guid id,
        CancellationToken ct);
}

public interface IHistoryRepository
{
    Task<Page<MovementDto>> MovementsAsync(
        PageQuery query,
        Guid? assetId,
        Guid? employeeScope,
        CancellationToken ct);

    Task<Page<MaintenanceDto>> MaintenancesAsync(
        PageQuery query,
        Guid? assetId,
        bool openOnly,
        CancellationToken ct);

    Task<Maintenance?> MaintenanceAsync(Guid id, CancellationToken ct);

    Task<Page<AuditDto>> AuditAsync(PageQuery query, CancellationToken ct);

    Task<DashboardDto> DashboardAsync(CancellationToken ct);
}
