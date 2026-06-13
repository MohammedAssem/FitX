using FitX.Application.DTOs.Nutrition;
using FitX.Application.Services;
using FitX.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FitX.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/meal-plans")]
public class MealPlansController : ControllerBase
{
    private readonly IMealPlanService _service;
    public MealPlansController(IMealPlanService service) => _service = service;

    // ---------- Meal plans ----------

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] MealPlanQuery query, CancellationToken ct)
        => Ok(await _service.GetAllAsync(query, ct));

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetById(long id, CancellationToken ct)
    {
        var r = await _service.GetByIdAsync(id, ct);
        return r.Succeeded ? Ok(r.Data) : NotFound(new { r.Error });
    }

    /// <summary>Trainee's currently active plan (or null).</summary>
    [HttpGet("mine/active")]
    public async Task<IActionResult> GetMyActive(CancellationToken ct)
    {
        var r = await _service.GetMyActiveAsync(ct);
        return r.Succeeded ? Ok(r.Data) : BadRequest(new { r.Error });
    }

    [HttpPost("{id:long}/activate")]
    public async Task<IActionResult> SetActive(long id, CancellationToken ct)
    {
        var r = await _service.SetActiveAsync(id, ct);
        return r.Succeeded ? NoContent() : BadRequest(new { r.Error });
    }

    [HttpDelete("{id:long}")]
    [Authorize(Roles = $"{UserRole.SuperAdmin},{UserRole.Admin},{UserRole.Coach},{UserRole.Trainee}")]
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        var r = await _service.DeleteAsync(id, ct);
        return r.Succeeded ? NoContent() : BadRequest(new { r.Error });
    }

    // ---------- Daily tracking ----------

    [HttpGet("tracking/today")]
    public async Task<IActionResult> GetToday(CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow.Date);
        var r = await _service.GetTrackingForDateAsync(today, ct);
        return r.Succeeded ? Ok(r.Data) : BadRequest(new { r.Error });
    }

    [HttpGet("tracking/date/{date}")]
    public async Task<IActionResult> GetForDate(DateOnly date, CancellationToken ct)
    {
        var r = await _service.GetTrackingForDateAsync(date, ct);
        return r.Succeeded ? Ok(r.Data) : BadRequest(new { r.Error });
    }

    [HttpGet("tracking/history")]
    public async Task<IActionResult> GetHistory([FromQuery] int days = 14, CancellationToken ct = default)
    {
        var r = await _service.GetTrackingHistoryAsync(days, ct);
        return r.Succeeded ? Ok(r.Data) : BadRequest(new { r.Error });
    }

    [HttpPost("tracking")]
    public async Task<IActionResult> UpsertTracking([FromBody] UpsertDailyTrackingRequest request, CancellationToken ct)
    {
        var r = await _service.UpsertTrackingAsync(request, ct);
        return r.Succeeded ? Ok(r.Data) : BadRequest(new { r.Error });
    }

    [HttpDelete("tracking/{id:long}")]
    public async Task<IActionResult> DeleteTracking(long id, CancellationToken ct)
    {
        var r = await _service.DeleteTrackingAsync(id, ct);
        return r.Succeeded ? NoContent() : BadRequest(new { r.Error });
    }
}
