using FitX.Application.DTOs.Assessment;
using FitX.Application.Services;
using FitX.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FitX.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/assessments")]
public class AssessmentsController : ControllerBase
{
    private readonly IAssessmentService _service;
    public AssessmentsController(IAssessmentService service) => _service = service;

    /// <summary>Paged list. Scoped to caller's gym for Admin/Coach; SuperAdmin sees all.</summary>
    [HttpGet]
    [Authorize(Roles = $"{UserRole.SuperAdmin},{UserRole.Admin},{UserRole.Coach}")]
    public async Task<IActionResult> GetAll([FromQuery] AssessmentQuery query, CancellationToken ct)
        => Ok(await _service.GetAllAsync(query, ct));

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetById(long id, CancellationToken ct)
    {
        var r = await _service.GetByIdAsync(id, ct);
        return r.Succeeded ? Ok(r.Data) : NotFound(new { r.Error });
    }

    /// <summary>The current trainee's own most recent assessment (or null).</summary>
    [HttpGet("mine")]
    public async Task<IActionResult> GetMine(CancellationToken ct)
    {
        var r = await _service.GetMineAsync(ct);
        return r.Succeeded ? Ok(r.Data) : BadRequest(new { r.Error });
    }

    /// <summary>
    /// Prefill payload combining (a) latest assessment if any with (b) <c>dbo.Users</c> stats.
    /// Trainees always get their own; staff can pass <c>userId</c> to prefill another's.
    /// </summary>
    [HttpGet("prefill")]
    public async Task<IActionResult> GetPrefill([FromQuery] long? userId, CancellationToken ct)
    {
        var r = await _service.GetPrefillAsync(userId, ct);
        return r.Succeeded ? Ok(r.Data) : BadRequest(new { r.Error });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateAssessmentRequest request, CancellationToken ct)
    {
        var r = await _service.CreateAsync(request, ct);
        return r.Succeeded ? Ok(r.Data) : BadRequest(new { r.Error });
    }

    [HttpPut("{id:long}")]
    public async Task<IActionResult> Update(long id, [FromBody] UpdateAssessmentRequest request, CancellationToken ct)
    {
        var r = await _service.UpdateAsync(id, request, ct);
        return r.Succeeded ? Ok(r.Data) : BadRequest(new { r.Error });
    }

    [HttpDelete("{id:long}")]
    [Authorize(Roles = $"{UserRole.SuperAdmin},{UserRole.Admin},{UserRole.Coach}")]
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        var r = await _service.DeleteAsync(id, ct);
        return r.Succeeded ? NoContent() : BadRequest(new { r.Error });
    }
}
