using System.Linq.Expressions;
using AssetControl.Application.DTOs;
using AssetControl.Application.Interfaces.Repositories;
using AssetControl.Domain.Entities;
using AssetControl.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AssetControl.Infrastructure.Repositories;

public sealed class AssetRepository(AppDbContext db) : IAssetRepository
{
    internal static readonly Expression<Func<Asset, AssetDto>> Projection = a => new AssetDto(
        a.Id,
        a.Name,
        a.Code,
        a.SerialNumber,
        a.Category.Name,
        a.CategoryId,
        a.Department.Name,
        a.DepartmentId,
        a.Manufacturer,
        a.Model,
        a.AcquiredOn,
        a.AcquisitionCost,
        a.Description,
        a.Status,
        a.Assignments.Where(x => x.ReturnedAt == null)
            .Select(x => x.Employee.Name)
            .FirstOrDefault(),
        a.Assignments.Where(x => x.ReturnedAt == null)
            .Select(x => (Guid?)x.EmployeeId)
            .FirstOrDefault(),
        a.CreatedAt,
        Convert.ToBase64String(a.Version));

    public Task<Asset?> FindAsync(Guid id, CancellationToken ct) =>
        db.Assets
            .Include(x => x.Assignments.Where(a => a.ReturnedAt == null))
            .Include(x => x.Maintenances.Where(m => m.Status == Domain.Enums.MaintenanceStatus.Open))
            .AsSplitQuery()
            .SingleOrDefaultAsync(x => x.Id == id, ct);

    private IQueryable<Asset> Scoped(Guid? employee) =>
        employee.HasValue
            ? db.Assets.Where(a => a.Assignments.Any(x => x.ReturnedAt == null && x.EmployeeId == employee))
            : db.Assets;

    public Task<AssetDto?> DetailAsync(Guid id, Guid? employeeScope, CancellationToken ct)
        => Scoped(employeeScope)
            .AsNoTracking()
            .Where(x => x.Id == id)
            .Select(Projection)
            .SingleOrDefaultAsync(ct);

    public async Task<Page<AssetDto>> ListAsync(PageQuery query, Guid? employeeScope, CancellationToken ct)
    {
        var rows = Scoped(employeeScope)
            .AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Search))
            rows = rows.Where(a => a.Name.Contains(query.Search)
                || a.Code.Contains(query.Search)
                || (a.SerialNumber != null && a.SerialNumber.Contains(query.Search)));
        if (query.CategoryId.HasValue)
            rows = rows.Where(a => a.CategoryId == query.CategoryId);
        if (query.DepartmentId.HasValue)
            rows = rows.Where(a => a.DepartmentId == query.DepartmentId);
        if (query.EmployeeId.HasValue)
            rows = rows.Where(a => a.Assignments.Any(x => x.ReturnedAt == null && x.EmployeeId == query.EmployeeId));
        if (query.Status.HasValue)
            rows = rows.Where(a => a.Status == query.Status);

        return new(
            await rows.OrderBy(a => a.Name)
                .ThenBy(a => a.Id)
                .Skip((query.Page - 1) * query.PageSize)
                .Take(query.PageSize)
                .Select(Projection)
                .ToListAsync(ct),
            await rows.CountAsync(ct),
            query.Page,
            query.PageSize);
    }

    public void Add(Asset asset) => db.Assets.Add(asset);

    public Task SaveAsync(
        string actor,
        string operation,
        string entity,
        Guid id,
        CancellationToken ct)
        => db.SaveAuditedAsync(
            actor,
            operation,
            entity,
            id.ToString(),
            ct);
}
