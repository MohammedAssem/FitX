using FitX.Application.DTOs.Diet;
using FitX.Application.Services;
using FitX.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FitX.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/diet")]
public class DietController : ControllerBase
{
    private readonly IDietService _service;
    public DietController(IDietService service) => _service = service;

    [HttpGet("trainee/{traineeId:long}")]
    public async Task<IActionResult> GetForTrainee(long traineeId, CancellationToken ct)
        => Ok(await _service.GetForTraineeAsync(traineeId, ct));

    [HttpPost]
    [Authorize(Roles = $"{UserRole.Coach},{UserRole.Admin},{UserRole.SuperAdmin}")]
    public async Task<IActionResult> Create([FromBody] CreateDietPlanRequest request, CancellationToken ct)
    {
        var r = await _service.CreateAsync(request, ct);
        return r.Succeeded ? Ok(r.Data) : BadRequest(new { r.Error });
    }
}
