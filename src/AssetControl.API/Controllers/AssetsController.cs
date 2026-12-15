using AssetControl.Application.DTOs;
using AssetControl.Application.Interfaces.Services;
using AssetControl.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AssetControl.API.Controllers;

[ApiController, Route("api/assets"), Authorize]
public sealed class AssetsController(AssetService service) : ControllerBase
{
    [HttpGet]
    public Task<Page<AssetDto>> List([FromQuery] PageQuery q, CancellationToken ct) =>
        service.ListAsync(q, ct);

    [HttpGet("{id:guid}")]
    public Task<AssetDto> Get(Guid id, CancellationToken ct) => service.GetAsync(id, ct);

    [HttpPost, Authorize(Roles = Roles.Managers)]
    public async Task<IActionResult> Create(AssetInput input, CancellationToken ct)
    {
        var result = await service.CreateAsync(input, ct);

        return CreatedAtAction(nameof(Get), new
        {
            id = result.Id
        }, result);
    }

    [HttpPut("{id:guid}"), Authorize(Roles = Roles.Managers)]
    public Task<AssetDto> Update(Guid id, AssetInput input, CancellationToken ct) =>
        service.UpdateAsync(id, input, ct);

    [HttpGet("{id:guid}/movements")]
    public Task<Page<MovementDto>> History(Guid id, [FromQuery] PageQuery q, CancellationToken ct) =>
        service.HistoryAsync(id, q, ct);

    [HttpPost("{id:guid}/assignments"), Authorize(Roles = Roles.Managers)]
    public Task<IActionResult> Assign(Guid id, AssetOperation input, CancellationToken ct) =>
        Operate(id, "Assignment", input, ct);

    [HttpPost("{id:guid}/returns"), Authorize(Roles = Roles.Managers)]
    public Task<IActionResult> Return(Guid id, AssetOperation input, CancellationToken ct) =>
        Operate(id, "Return", input, ct);

    [HttpPost("{id:guid}/transfers"), Authorize(Roles = Roles.Managers)]
    public Task<IActionResult> Transfer(Guid id, AssetOperation input, CancellationToken ct) =>
        Operate(id, "Transfer", input, ct);

    [HttpPost("{id:guid}/retire"), Authorize(Roles = Roles.Managers)]
    public Task<IActionResult> Retire(Guid id, AssetOperation input, CancellationToken ct) =>
        Operate(id, "Retirement", input, ct);

    private async Task<IActionResult> Operate(
        Guid id,
        string operation,
        AssetOperation input,
        CancellationToken ct)
    {
        await service.OperateAsync(id, operation, input, ct);

        return NoContent();
    }
}
