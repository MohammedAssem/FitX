using FitX.Application.DTOs.Progress;
using FitX.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FitX.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/progress")]
public class ProgressController : ControllerBase
{
    private readonly IProgressService _service;
    public ProgressController(IProgressService service) => _service = service;

    [HttpGet("{traineeId:long}")]
    public async Task<IActionResult> GetForTrainee(long traineeId, CancellationToken ct)
        => Ok(await _service.GetForTraineeAsync(traineeId, ct));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateProgressLogRequest request, CancellationToken ct)
    {
        var r = await _service.CreateAsync(request, ct);
        return r.Succeeded ? Ok(r.Data) : BadRequest(new { r.Error });
    }
}
