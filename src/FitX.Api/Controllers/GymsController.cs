using FitX.Application.Common;
using FitX.Application.DTOs.Gym;
using FitX.Application.Services;
using FitX.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FitX.Api.Controllers;

[ApiController]
[Authorize(Roles = UserRole.SuperAdmin)]
[Route("api/gyms")]
public class GymsController : ControllerBase
{
    private readonly IGymService _service;
    public GymsController(IGymService service) => _service = service;

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] PageQuery query, CancellationToken ct)
        => Ok(await _service.GetAllAsync(query, ct));

    [HttpGet("lookup")]
    [AllowAnonymous]
    public async Task<IActionResult> Lookup([FromQuery] string? q, CancellationToken ct)
        => Ok(await _service.GetLookupAsync(q, ct));

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetById(long id, CancellationToken ct)
    {
        var r = await _service.GetByIdAsync(id, ct);
        return r.Succeeded ? Ok(r.Data) : NotFound(new { r.Error });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateGymRequest request, CancellationToken ct)
    {
        var r = await _service.CreateAsync(request, ct);
        return r.Succeeded ? Ok(r.Data) : BadRequest(new { r.Error });
    }

    [HttpPut("{id:long}")]
    public async Task<IActionResult> Update(long id, [FromBody] UpdateGymRequest request, CancellationToken ct)
    {
        var r = await _service.UpdateAsync(id, request, ct);
        return r.Succeeded ? Ok(r.Data) : BadRequest(new { r.Error });
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        var r = await _service.DeleteAsync(id, ct);
        return r.Succeeded ? NoContent() : BadRequest(new { r.Error });
    }
}
