using AssetControl.Application.DTOs;
using AssetControl.Application.Interfaces.Repositories;
using AssetControl.Domain.Entities;
using AssetControl.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AssetControl.Infrastructure.Repositories;

public sealed class DirectoryRepository(AppDbContext db) : IDirectoryRepository
{
    public Task<Category?> CategoryAsync(Guid id, CancellationToken ct) =>
        db.Categories.SingleOrDefaultAsync(x => x.Id == id, ct);

    public Task<Department?> DepartmentAsync(Guid id, CancellationToken ct) =>
        db.Departments.SingleOrDefaultAsync(x => x.Id == id, ct);

    public Task<Employee?> EmployeeAsync(Guid id, CancellationToken ct) =>
        db.Employees.SingleOrDefaultAsync(x => x.Id == id, ct);

    public Task<Page<DirectoryDto>> CategoriesAsync(PageQuery query, CancellationToken ct) =>
        DirectoryPage(db.Categories, query, ct);

    public Task<Page<DirectoryDto>> DepartmentsAsync(PageQuery query, CancellationToken ct) =>
        DirectoryPage(db.Departments, query, ct);

    private static async Task<Page<DirectoryDto>> DirectoryPage<T>(
        IQueryable<T> rows,
        PageQuery q,
        CancellationToken ct) where T : DirectoryEntry
    {
        rows = rows.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q.Search))
            rows = rows.Where(x => x.Name.Contains(q.Search));
        if (q.IsActive.HasValue)
            rows = rows.Where(x => x.IsActive == q.IsActive);

        var total = await rows.CountAsync(ct);

        return new(
            await rows.OrderBy(x => x.Name)
                .ThenBy(x => x.Id)
                .Skip((q.Page - 1) * q.PageSize)
                .Take(q.PageSize)
                .Select(x => new DirectoryDto(
                    x.Id,
                    x.Name,
                    x.Description,
                    x.IsActive,
                    Convert.ToBase64String(x.Version)))
                .ToListAsync(ct),
            total,
            q.Page,
            q.PageSize);
    }

    public async Task<Page<EmployeeDto>> EmployeesAsync(PageQuery q, CancellationToken ct)
    {
        var rows = db.Employees.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(q.Search))
            rows = rows.Where(x => x.Name.Contains(q.Search)
                || x.Email.Contains(q.Search)
                || x.Registration.Contains(q.Search));
        if (q.DepartmentId.HasValue)
            rows = rows.Where(x => x.DepartmentId == q.DepartmentId);
        if (q.IsActive.HasValue)
            rows = rows.Where(x => x.IsActive == q.IsActive);

        return new(
            await rows.OrderBy(x => x.Name)
                .ThenBy(x => x.Id)
                .Skip((q.Page - 1) * q.PageSize)
                .Take(q.PageSize)
                .Select(x => new EmployeeDto(
                    x.Id,
                    x.Name,
                    x.Email,
                    x.Registration,
                    x.JobTitle,
                    x.DepartmentId,
                    x.Department.Name,
                    x.IsActive,
                    Convert.ToBase64String(x.Version)))
                .ToListAsync(ct),
            await rows.CountAsync(ct),
            q.Page,
            q.PageSize);
    }

    public void AddCategory(Category entity) => db.Categories.Add(entity);

    public void AddDepartment(Department entity) => db.Departments.Add(entity);

    public void AddEmployee(Employee entity) => db.Employees.Add(entity);

    public Task SaveAsync(
        string actor,
        string operation,
        string entity,
        Guid id,
        CancellationToken ct) =>
        db.SaveAuditedAsync(
            actor,
            operation,
            entity,
            id.ToString(),
            ct);
}
