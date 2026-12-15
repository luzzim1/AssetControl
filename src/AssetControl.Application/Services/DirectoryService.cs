using AssetControl.Application.Common;
using AssetControl.Application.DTOs;
using AssetControl.Application.Interfaces.Repositories;
using AssetControl.Application.Interfaces.Services;
using AssetControl.Domain.Entities;
using AssetControl.Domain.Exceptions;

namespace AssetControl.Application.Services;

public sealed class DirectoryService(IDirectoryRepository repository, ICurrentUser user)
{
    private void RequireManager()
    {
        if (user.Role is not (Roles.Administrator or Roles.Technician))
            throw new ForbiddenException();
    }

    public Task<Page<DirectoryDto>> CategoriesAsync(PageQuery query, CancellationToken ct)
    {
        RequireManager();
        query.Validate();

        return repository.CategoriesAsync(query, ct);
    }

    public Task<Page<DirectoryDto>> DepartmentsAsync(PageQuery query, CancellationToken ct)
    {
        RequireManager();
        query.Validate();

        return repository.DepartmentsAsync(query, ct);
    }

    public Task<Page<EmployeeDto>> EmployeesAsync(PageQuery query, CancellationToken ct)
    {
        RequireManager();
        query.Validate();

        return repository.EmployeesAsync(query, ct);
    }

    public async Task<DirectoryDto> SaveCategoryAsync(Guid? id, DirectoryInput input, CancellationToken ct)
    {
        RequireManager();

        var entity = id.HasValue
            ? await repository.CategoryAsync(id.Value, ct) ?? throw new NotFoundException()
            : new Category(input.Name, input.Description);

        if (id.HasValue)
            Concurrency.Check(entity, input.Version);
        else
            repository.AddCategory(entity);

        entity.Update(input.Name, input.Description, input.IsActive);

        await repository.SaveAsync(
            user.Id,
            id.HasValue ? "Update" : "Create",
            "Category",
            entity.Id,
            ct);

        return new(
            entity.Id,
            entity.Name,
            entity.Description,
            entity.IsActive,
            Convert.ToBase64String(entity.Version));
    }

    public async Task<DirectoryDto> SaveDepartmentAsync(Guid? id, DirectoryInput input, CancellationToken ct)
    {
        RequireManager();

        var entity = id.HasValue
            ? await repository.DepartmentAsync(id.Value, ct) ?? throw new NotFoundException()
            : new Department(input.Name, input.Description);

        if (id.HasValue)
            Concurrency.Check(entity, input.Version);
        else
            repository.AddDepartment(entity);

        entity.Update(input.Name, input.Description, input.IsActive);

        await repository.SaveAsync(
            user.Id,
            id.HasValue ? "Update" : "Create",
            "Department",
            entity.Id,
            ct);

        return new(
            entity.Id,
            entity.Name,
            entity.Description,
            entity.IsActive,
            Convert.ToBase64String(entity.Version));
    }

    public async Task<EmployeeDto> SaveEmployeeAsync(Guid? id, EmployeeInput input, CancellationToken ct)
    {
        RequireManager();

        var department = await repository.DepartmentAsync(input.DepartmentId, ct);

        if (department is not { IsActive: true })
            throw new BusinessException("Departamento inexistente ou inativo.");

        var entity = id.HasValue
            ? await repository.EmployeeAsync(id.Value, ct) ?? throw new NotFoundException()
            : new Employee(
                input.Name,
                input.Email,
                input.Registration,
                input.JobTitle,
                input.DepartmentId);

        if (id.HasValue)
            Concurrency.Check(entity, input.Version);
        else
            repository.AddEmployee(entity);

        entity.Update(
            input.Name,
            input.Email,
            input.Registration,
            input.JobTitle,
            input.DepartmentId,
            input.IsActive);

        await repository.SaveAsync(
            user.Id,
            id.HasValue ? "Update" : "Create",
            "Employee",
            entity.Id,
            ct);

        return new(
            entity.Id,
            entity.Name,
            entity.Email,
            entity.Registration,
            entity.JobTitle,
            entity.DepartmentId,
            department.Name,
            entity.IsActive,
            Convert.ToBase64String(entity.Version));
    }
}
