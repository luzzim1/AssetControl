using AssetControl.Application.Common;
using AssetControl.Application.DTOs;
using AssetControl.Application.Interfaces.Repositories;
using AssetControl.Application.Interfaces.Services;
using AssetControl.Domain.Exceptions;

namespace AssetControl.Application.Services;

public sealed class MaintenanceService(IAssetRepository assets, IHistoryRepository history, ICurrentUser user)
{
    private void RequireManager()
    {
        if (user.Role is not (Roles.Administrator or Roles.Technician))
            throw new ForbiddenException();
    }

    public Task<Page<MaintenanceDto>> ListAsync(
        PageQuery query,
        Guid? assetId,
        bool openOnly,
        CancellationToken ct)
    {
        RequireManager();
        query.Validate();

        return history.MaintenancesAsync(query, assetId, openOnly, ct);
    }

    public async Task<Guid> OpenAsync(MaintenanceInput input, CancellationToken ct)
    {
        RequireManager();

        var asset = await assets.FindAsync(input.AssetId, ct) ?? throw new NotFoundException();

        Concurrency.Check(asset, input.Version);

        var maintenance = asset.OpenMaintenance(input.Problem, input.Type, input.Technician, user.Id);

        await assets.SaveAsync(
            user.Id,
            "Open",
            "Maintenance",
            maintenance.Id,
            ct);

        return maintenance.Id;
    }

    public async Task FinishAsync(
        Guid id,
        MaintenanceCompletion input,
        bool cancel,
        CancellationToken ct)
    {
        RequireManager();

        var maintenance = await history.MaintenanceAsync(id, ct) ?? throw new NotFoundException();
        var asset = await assets.FindAsync(maintenance.AssetId, ct) ?? throw new NotFoundException();

        Concurrency.Check(asset, input.Version);
        asset.FinishMaintenance(
            maintenance,
            input.Cost,
            input.FinishedAt,
            input.Notes,
            cancel);

        await assets.SaveAsync(
            user.Id,
            cancel ? "Cancel" : "Complete",
            "Maintenance",
            id,
            ct);
    }
}
