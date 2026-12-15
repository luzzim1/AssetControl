using AssetControl.Application.DTOs;
using AssetControl.Application.Interfaces.Repositories;
using AssetControl.Application.Interfaces.Services;
using AssetControl.Domain.Exceptions;

namespace AssetControl.Application.Services;

public sealed class ReportService(IHistoryRepository history, ICurrentUser user)
{
    private void RequireManager()
    {
        if (user.Role is not (Roles.Administrator or Roles.Technician))
            throw new ForbiddenException();
    }

    public Task<DashboardDto> DashboardAsync(CancellationToken ct)
    {
        RequireManager();

        return history.DashboardAsync(ct);
    }

    public Task<Page<MovementDto>> MovementsAsync(PageQuery query, CancellationToken ct)
    {
        RequireManager();
        query.Validate();

        return history.MovementsAsync(query, null, null, ct);
    }

    public Task<Page<AuditDto>> AuditAsync(PageQuery query, CancellationToken ct)
    {
        if (user.Role != Roles.Administrator)
            throw new ForbiddenException();

        query.Validate();

        return history.AuditAsync(query, ct);
    }
}
