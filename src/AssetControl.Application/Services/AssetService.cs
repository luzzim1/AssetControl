using AssetControl.Application.Common;
using AssetControl.Application.DTOs;
using AssetControl.Application.Interfaces.Repositories;
using AssetControl.Application.Interfaces.Services;
using AssetControl.Domain.Entities;
using AssetControl.Domain.Exceptions;

namespace AssetControl.Application.Services;

public sealed class AssetService(
    IAssetRepository assets,
    IDirectoryRepository directory,
    IHistoryRepository history,
    ICurrentUser user)
{
    private Guid? Scope => user.Role == Roles.Employee ? user.EmployeeId ?? Guid.Empty : null;

    private void RequireManager()
    {
        if (user.Role is not (Roles.Administrator or Roles.Technician))
            throw new ForbiddenException();
    }

    public Task<Page<AssetDto>> ListAsync(PageQuery query, CancellationToken ct)
    {
        query.Validate();

        return assets.ListAsync(query, Scope, ct);
    }

    public async Task<AssetDto> GetAsync(Guid id, CancellationToken ct)
        => await assets.DetailAsync(id, Scope, ct) ?? throw new NotFoundException();

    public async Task<AssetDto> CreateAsync(AssetInput input, CancellationToken ct)
    {
        RequireManager();
        await ValidateDirectory(input, ct);

        var asset = new Asset(
            input.Name,
            input.Code,
            input.SerialNumber,
            input.CategoryId,
            input.DepartmentId,
            input.Manufacturer,
            input.Model,
            input.AcquiredOn,
            input.AcquisitionCost,
            input.Description);

        assets.Add(asset);

        await assets.SaveAsync(
            user.Id,
            "Create",
            "Asset",
            asset.Id,
            ct);

        return await GetAsync(asset.Id, ct);
    }

    public async Task<AssetDto> UpdateAsync(Guid id, AssetInput input, CancellationToken ct)
    {
        RequireManager();

        var asset = await Load(id, input.Version, ct);

        await ValidateDirectory(input, ct);
        asset.Update(
            input.Name,
            input.Code,
            input.SerialNumber,
            input.CategoryId,
            input.DepartmentId,
            input.Manufacturer,
            input.Model,
            input.AcquiredOn,
            input.AcquisitionCost,
            input.Description);

        await assets.SaveAsync(
            user.Id,
            "Update",
            "Asset",
            id,
            ct);

        return await GetAsync(id, ct);
    }

    public async Task OperateAsync(
        Guid id,
        string operation,
        AssetOperation input,
        CancellationToken ct)
    {
        RequireManager();

        var asset = await Load(id, input.Version, ct);

        switch (operation)
        {
            case "Assignment":
                var employee = await directory.EmployeeAsync(input.EmployeeId ?? Guid.Empty, ct)
                    ?? throw new NotFoundException("Colaborador não encontrado.");
                var employeeDepartment = await directory.DepartmentAsync(employee.DepartmentId, ct);

                if (employeeDepartment is not { IsActive: true })
                    throw new BusinessException("Departamento do colaborador inativo.");

                asset.Assign(employee, user.Id, input.Notes);
                break;

            case "Return":
                asset.Return(user.Id, input.Notes);
                break;

            case "Transfer":
                asset.Transfer(
                    await directory.DepartmentAsync(input.DepartmentId ?? Guid.Empty, ct)
                        ?? throw new NotFoundException("Departamento não encontrado."),
                    user.Id,
                    input.Notes);
                break;

            case "Retirement":
                asset.Retire(user.Id, input.Notes);
                break;

            default:
                throw new BusinessException("Operação inválida.");
        }

        await assets.SaveAsync(
            user.Id,
            operation,
            "Asset",
            id,
            ct);
    }

    public async Task<Page<MovementDto>> HistoryAsync(Guid id, PageQuery query, CancellationToken ct)
    {
        await GetAsync(id, ct);
        query.Validate();

        return await history.MovementsAsync(query, id, Scope, ct);
    }

    private async Task<Asset> Load(Guid id, string? version, CancellationToken ct)
    {
        var asset = await assets.FindAsync(id, ct) ?? throw new NotFoundException();

        Concurrency.Check(asset, version);

        return asset;
    }

    private async Task ValidateDirectory(AssetInput input, CancellationToken ct)
    {
        if (await directory.CategoryAsync(input.CategoryId, ct) is not { IsActive: true })
            throw new BusinessException("Categoria inexistente ou inativa.");
        if (await directory.DepartmentAsync(input.DepartmentId, ct) is not { IsActive: true })
            throw new BusinessException("Departamento inexistente ou inativo.");
    }
}
