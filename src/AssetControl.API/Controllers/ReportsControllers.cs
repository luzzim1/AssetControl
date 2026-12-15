using AssetControl.Application.DTOs;
using AssetControl.Application.Interfaces.Services;
using AssetControl.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AssetControl.API.Controllers;

[ApiController, Route("api/maintenances"), Authorize(Roles = Roles.Managers)]
public sealed class MaintenancesController(MaintenanceService service) : ControllerBase
{
    [HttpGet]
    public Task<Page<MaintenanceDto>> List(
        [FromQuery] PageQuery q,
        [FromQuery] Guid? assetId,
        [FromQuery] bool openOnly,
        CancellationToken ct) =>
        service.ListAsync(q, assetId, openOnly, ct);

    [HttpPost]
    public async Task<IActionResult> Create(MaintenanceInput input, CancellationToken ct)
    {
        var id = await service.OpenAsync(input, ct);

        return Created($"/api/maintenances?assetId={input.AssetId}", new
        {
            id
        });
    }

    [HttpPost("{id:guid}/complete")]
    public async Task<IActionResult> Complete(Guid id, MaintenanceCompletion input, CancellationToken ct)
    {
        await service.FinishAsync(id, input, false, ct);

        return NoContent();
    }

    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id, MaintenanceCompletion input, CancellationToken ct)
    {
        await service.FinishAsync(id, input, true, ct);

        return NoContent();
    }
}

[ApiController, Authorize(Roles = Roles.Managers)]
public sealed class ReportsController(ReportService service) : ControllerBase
{
    [HttpGet("api/dashboard")]
    public Task<DashboardDto> Dashboard(CancellationToken ct) => service.DashboardAsync(ct);

    [HttpGet("api/movements")]
    public Task<Page<MovementDto>> Movements([FromQuery] PageQuery q, CancellationToken ct) =>
        service.MovementsAsync(q, ct);

    [HttpGet("api/audit-logs"), Authorize(Roles = Roles.Administrator)]
    public Task<Page<AuditDto>> Audit([FromQuery] PageQuery q, CancellationToken ct) =>
        service.AuditAsync(q, ct);
}
