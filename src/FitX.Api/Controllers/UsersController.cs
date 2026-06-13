using FitX.Application.DTOs.Users;
using FitX.Application.Services;
using FitX.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FitX.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/users")]
public class UsersController : ControllerBase
{
    private readonly IUserManagementService _service;
    public UsersController(IUserManagementService service) => _service = service;

    [HttpGet]
    [Authorize(Roles = $"{UserRole.Admin},{UserRole.SuperAdmin}")]
    public async Task<IActionResult> GetAll([FromQuery] UserListQuery query, CancellationToken ct)
        => Ok(await _service.GetUsersAsync(query, ct));

    [HttpGet("{id:long}")]
    [Authorize(Roles = $"{UserRole.Admin},{UserRole.SuperAdmin}")]
    public async Task<IActionResult> GetById(long id, CancellationToken ct)
    {
        var r = await _service.GetByIdAsync(id, ct);
        return r.Succeeded ? Ok(r.Data) : NotFound(new { r.Error });
    }

    [HttpPut("{id:long}/active")]
    [Authorize(Roles = $"{UserRole.Admin},{UserRole.SuperAdmin}")]
    public async Task<IActionResult> SetActive(long id, [FromBody] SetUserActiveRequest request, CancellationToken ct)
    {
        var r = await _service.SetActiveAsync(id, request.IsActive, ct);
        return r.Succeeded ? Ok(r.Data) : BadRequest(new { r.Error });
    }

    [HttpPut("{id:long}/role")]
    [Authorize(Roles = $"{UserRole.Admin},{UserRole.SuperAdmin}")]
    public async Task<IActionResult> ChangeRole(long id, [FromBody] ChangeUserRoleRequest request, CancellationToken ct)
    {
        var r = await _service.ChangeRoleAsync(id, request.Role, ct);
        return r.Succeeded ? Ok(r.Data) : BadRequest(new { r.Error });
    }

    [HttpPut("{id:long}")]
    [Authorize(Roles = $"{UserRole.Admin},{UserRole.SuperAdmin}")]
    public async Task<IActionResult> Update(long id, [FromBody] UpdateUserRequest request, CancellationToken ct)
    {
        var r = await _service.UpdateAsync(id, request, ct);
        return r.Succeeded ? Ok(r.Data) : BadRequest(new { r.Error });
    }

    [HttpDelete("{id:long}")]
    [Authorize(Roles = $"{UserRole.Admin},{UserRole.SuperAdmin}")]
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        var r = await _service.DeleteAsync(id, ct);
        return r.Succeeded ? NoContent() : BadRequest(new { r.Error });
    }

    /// <summary>Update profile photo. Anyone signed-in can update their own photo;
    /// Admin/SuperAdmin can update users in their scope (delegated inside the service).</summary>
    [HttpPut("{id:long}/photo")]
    public async Task<IActionResult> UpdatePhoto(long id, [FromBody] UpdatePhotoRequest request, CancellationToken ct)
    {
        var r = await _service.UpdateProfilePhotoAsync(id, request.Url, ct);
        return r.Succeeded ? Ok(r.Data) : BadRequest(new { r.Error });
    }

    public class UpdatePhotoRequest { public string? Url { get; set; } }
}
