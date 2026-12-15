using AssetControl.Application.DTOs;
using AssetControl.Application.Interfaces.Services;
using AssetControl.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AssetControl.API.Controllers;

[ApiController, Route("api/categories"), Authorize(Roles = Roles.Managers)]
public sealed class CategoriesController(DirectoryService service) : ControllerBase
{
    [HttpGet]
    public Task<Page<DirectoryDto>> List([FromQuery] PageQuery q, CancellationToken ct) =>
        service.CategoriesAsync(q, ct);

    [HttpPost]
    public async Task<IActionResult> Create(DirectoryInput input, CancellationToken ct)
    {
        var r = await service.SaveCategoryAsync(null, input, ct);

        return Created($"/api/categories/{r.Id}", r);
    }

    [HttpPut("{id:guid}")]
    public Task<DirectoryDto> Update(Guid id, DirectoryInput input, CancellationToken ct) =>
        service.SaveCategoryAsync(id, input, ct);
}

[ApiController, Route("api/departments"), Authorize(Roles = Roles.Managers)]
public sealed class DepartmentsController(DirectoryService service, AssetService assets) : ControllerBase
{
    [HttpGet]
    public Task<Page<DirectoryDto>> List([FromQuery] PageQuery q, CancellationToken ct) =>
        service.DepartmentsAsync(q, ct);

    [HttpPost]
    public async Task<IActionResult> Create(DirectoryInput input, CancellationToken ct)
    {
        var r = await service.SaveDepartmentAsync(null, input, ct);

        return Created($"/api/departments/{r.Id}", r);
    }

    [HttpPut("{id:guid}")]
    public Task<DirectoryDto> Update(Guid id, DirectoryInput input, CancellationToken ct) =>
        service.SaveDepartmentAsync(id, input, ct);

    [HttpGet("{id:guid}/assets")]
    public Task<Page<AssetDto>> Assets(Guid id, [FromQuery] PageQuery q, CancellationToken ct)
    {
        q.DepartmentId = id;

        return assets.ListAsync(q, ct);
    }
}

[ApiController, Route("api/employees"), Authorize(Roles = Roles.Managers)]
public sealed class EmployeesController(DirectoryService service) : ControllerBase
{
    [HttpGet]
    public Task<Page<EmployeeDto>> List([FromQuery] PageQuery q, CancellationToken ct) =>
        service.EmployeesAsync(q, ct);

    [HttpPost]
    public async Task<IActionResult> Create(EmployeeInput input, CancellationToken ct)
    {
        var r = await service.SaveEmployeeAsync(null, input, ct);

        return Created($"/api/employees/{r.Id}", r);
    }

    [HttpPut("{id:guid}")]
    public Task<EmployeeDto> Update(Guid id, EmployeeInput input, CancellationToken ct) =>
        service.SaveEmployeeAsync(id, input, ct);
}
