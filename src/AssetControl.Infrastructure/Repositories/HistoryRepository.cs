using AssetControl.Application.DTOs;
using AssetControl.Application.Interfaces.Repositories;
using AssetControl.Domain.Entities;
using AssetControl.Domain.Enums;
using AssetControl.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AssetControl.Infrastructure.Repositories;

public sealed class HistoryRepository(AppDbContext db) : IHistoryRepository
{
    public async Task<Page<MovementDto>> MovementsAsync(
        PageQuery q,
        Guid? assetId,
        Guid? employeeScope,
        CancellationToken ct)
    {
        var rows = db.Movements.AsNoTracking();

        if (assetId.HasValue)
            rows = rows.Where(x => x.AssetId == assetId);
        if (employeeScope.HasValue)
            rows = rows.Where(x => x.EmployeeId == employeeScope);
        if (!string.IsNullOrWhiteSpace(q.Search))
            rows = rows.Where(x => x.Asset.Name.Contains(q.Search) || x.Asset.Code.Contains(q.Search));

        var result = rows.OrderByDescending(x => x.CreatedAt)
            .ThenBy(x => x.Id)
            .Skip((q.Page - 1) * q.PageSize)
            .Take(q.PageSize)
            .Select(x => new MovementDto(
                x.Id,
                x.AssetId,
                x.Asset.Name,
                x.Asset.Code,
                x.Type,
                db.Users.Where(u => u.Id == x.ActorId)
                    .Select(u => u.Name)
                    .FirstOrDefault() ?? x.ActorId,
                db.Employees.Where(e => e.Id == x.EmployeeId)
                    .Select(e => e.Name)
                    .FirstOrDefault(),
                db.Departments.Where(d => d.Id == x.FromDepartmentId)
                    .Select(d => d.Name)
                    .FirstOrDefault(),
                db.Departments.Where(d => d.Id == x.ToDepartmentId)
                    .Select(d => d.Name)
                    .First(),
                x.Notes,
                x.CreatedAt));

        return new(await result.ToListAsync(ct), await rows.CountAsync(ct), q.Page, q.PageSize);
    }

    public async Task<Page<MaintenanceDto>> MaintenancesAsync(
        PageQuery q,
        Guid? assetId,
        bool openOnly,
        CancellationToken ct)
    {
        var rows = db.Maintenances.AsNoTracking();

        if (assetId.HasValue)
            rows = rows.Where(x => x.AssetId == assetId);
        if (openOnly)
            rows = rows.Where(x => x.Status == MaintenanceStatus.Open);
        if (!string.IsNullOrWhiteSpace(q.Search))
            rows = rows.Where(x => x.Asset.Name.Contains(q.Search)
                || x.Problem.Contains(q.Search)
                || x.Asset.Code.Contains(q.Search));

        return new(
            await rows.OrderByDescending(x => x.CreatedAt)
                .ThenBy(x => x.Id)
                .Skip((q.Page - 1) * q.PageSize)
                .Take(q.PageSize)
                .Select(x => new MaintenanceDto(
                    x.Id,
                    x.AssetId,
                    x.Asset.Name,
                    x.Asset.Code,
                    x.Problem,
                    x.Technician,
                    x.Type,
                    x.Status,
                    x.CreatedAt,
                    x.FinishedAt,
                    x.Cost,
                    x.Notes,
                    Convert.ToBase64String(x.Asset.Version)))
                .ToListAsync(ct),
            await rows.CountAsync(ct),
            q.Page,
            q.PageSize);
    }

    public Task<Maintenance?> MaintenanceAsync(Guid id, CancellationToken ct) =>
        db.Maintenances.SingleOrDefaultAsync(x => x.Id == id, ct);

    public async Task<Page<AuditDto>> AuditAsync(PageQuery q, CancellationToken ct)
    {
        var rows = db.AuditLogs.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var isAssetId = Guid.TryParse(q.Search, out var assetId);

            rows = rows.Where(x => x.Entity.Contains(q.Search)
                || x.Operation.Contains(q.Search)
                || x.RecordId.Contains(q.Search)
                || (isAssetId && x.Entity == "Maintenance"
                    && db.Maintenances.Any(maintenance => maintenance.AssetId == assetId
                        && maintenance.Id.ToString().ToLower() == x.RecordId.ToLower())));
        }

        return new(
            await rows.OrderByDescending(x => x.CreatedAt)
                .ThenBy(x => x.Id)
                .Skip((q.Page - 1) * q.PageSize)
                .Take(q.PageSize)
                .Select(x => new AuditDto(
                    x.Id,
                    db.Users.Where(u => u.Id == x.ActorId)
                        .Select(u => u.Name)
                        .FirstOrDefault() ?? x.ActorId,
                    x.Operation,
                    x.Entity,
                    x.RecordId,
                    x.CreatedAt))
                .ToListAsync(ct),
            await rows.CountAsync(ct),
            q.Page,
            q.PageSize);
    }

    public async Task<DashboardDto> DashboardAsync(CancellationToken ct)
    {
        var counts = await db.Assets.AsNoTracking()
            .GroupBy(x => x.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        int Count(AssetStatus status) => counts.Where(x => x.Status == status)
            .Sum(x => x.Count);

        var categories = await db.Assets.GroupBy(x => x.Category.Name)
            .Select(g => new { Name = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.Name)
            .Select(x => new Distribution(x.Name, x.Count))
            .ToListAsync(ct);
        var departments = await db.Assets.GroupBy(x => x.Department.Name)
            .Select(g => new { Name = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.Name)
            .Select(x => new Distribution(x.Name, x.Count))
            .ToListAsync(ct);

        return new(
            counts.Sum(x => x.Count),
            Count(AssetStatus.Available),
            Count(AssetStatus.InUse),
            Count(AssetStatus.InMaintenance),
            Count(AssetStatus.Retired),
            await db.Assets.SumAsync(x => (decimal?)x.AcquisitionCost, ct) ?? 0,
            categories,
            departments,
            (await MovementsAsync(new PageQuery { PageSize = 5 }, null, null, ct)).Items,
            (await MaintenancesAsync(new PageQuery { PageSize = 5 }, null, true, ct)).Items);
    }
}
