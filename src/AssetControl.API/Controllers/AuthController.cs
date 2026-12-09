using AssetControl.Application.DTOs;
using AssetControl.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
namespace AssetControl.API.Controllers;

[ApiController, Route("api/auth"), Authorize]
public sealed class AuthController(IAuthService service) : ControllerBase
{
    [HttpPost("login"), AllowAnonymous, EnableRateLimiting("login")]
    public Task<LoginResult> Login(LoginInput input, CancellationToken ct) => service.LoginAsync(input, ct);
    [HttpGet("me")] public Task<UserDto> Me(CancellationToken ct) => service.MeAsync(ct);
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        await service.LogoutAsync(ct);
        return NoContent();
    }
    [HttpPut("password")]
    public async Task<IActionResult> Password(PasswordInput input, CancellationToken ct)
    {
        await service.ChangePasswordAsync(input, ct);
        return NoContent();
    }
}
[ApiController, Route("api/users"), Authorize(Roles = Roles.Administrator)]
public sealed class UsersController(IAuthService service) : ControllerBase
{
    [HttpGet] public Task<Page<UserDto>> List([FromQuery] PageQuery q, CancellationToken ct) => service.ListAsync(q, ct);
    [HttpPost]
    public async Task<IActionResult> Create(UserInput input, CancellationToken ct)
    {
        var result = await service.CreateAsync(input, ct);
        return Created($"/api/users/{result.Id}", result);
    }
    [HttpPut("{id}")] public Task<UserDto> Update(string id, UserUpdate input, CancellationToken ct) => service.UpdateAsync(id, input, ct);
}
