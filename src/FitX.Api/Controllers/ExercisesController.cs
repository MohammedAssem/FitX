using FitX.Application.Common;
using FitX.Application.DTOs.Exercise;
using FitX.Application.Services;
using FitX.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FitX.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/exercises")]
public class ExercisesController : ControllerBase
{
    private readonly IExerciseService _service;
    public ExercisesController(IExerciseService service) => _service = service;

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] PageQuery query, CancellationToken ct)
        => Ok(await _service.GetAllAsync(query, ct));

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetById(long id, CancellationToken ct)
    {
        var r = await _service.GetByIdAsync(id, ct);
        return r.Succeeded ? Ok(r.Data) : NotFound(new { r.Error });
    }

    [HttpPost]
    [Authorize(Roles = $"{UserRole.Coach},{UserRole.Admin},{UserRole.SuperAdmin}")]
    public async Task<IActionResult> Create([FromBody] CreateExerciseRequest request, CancellationToken ct)
    {
        var r = await _service.CreateAsync(request, ct);
        return r.Succeeded ? Ok(r.Data) : BadRequest(new { r.Error });
    }

    [HttpPut("{id:long}")]
    [Authorize(Roles = $"{UserRole.Coach},{UserRole.Admin},{UserRole.SuperAdmin}")]
    public async Task<IActionResult> Update(long id, [FromBody] UpdateExerciseRequest request, CancellationToken ct)
    {
        var r = await _service.UpdateAsync(id, request, ct);
        return r.Succeeded ? Ok(r.Data) : BadRequest(new { r.Error });
    }

    [HttpDelete("{id:long}")]
    [Authorize(Roles = $"{UserRole.Coach},{UserRole.Admin},{UserRole.SuperAdmin}")]
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        var r = await _service.DeleteAsync(id, ct);
        return r.Succeeded ? NoContent() : BadRequest(new { r.Error });
    }
}
