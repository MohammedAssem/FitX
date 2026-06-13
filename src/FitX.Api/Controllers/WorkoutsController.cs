using FitX.Application.Common;
using FitX.Application.DTOs.Workout;
using FitX.Application.Services;
using FitX.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FitX.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/workouts")]
public class WorkoutsController : ControllerBase
{
    private readonly IWorkoutService _service;
    public WorkoutsController(IWorkoutService service) => _service = service;

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] PageQuery query, [FromQuery] long? traineeId, [FromQuery] bool? templatesOnly, CancellationToken ct)
        => Ok(await _service.GetAllAsync(query, traineeId, templatesOnly, ct));

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetById(long id, CancellationToken ct)
    {
        var r = await _service.GetByIdAsync(id, ct);
        return r.Succeeded ? Ok(r.Data) : NotFound(new { r.Error });
    }

    [HttpPost]
    [Authorize(Roles = $"{UserRole.Coach},{UserRole.Admin},{UserRole.SuperAdmin}")]
    public async Task<IActionResult> Create([FromBody] CreateWorkoutPlanRequest request, CancellationToken ct)
    {
        var r = await _service.CreateAsync(request, ct);
        return r.Succeeded ? Ok(r.Data) : BadRequest(new { r.Error });
    }

    [HttpPut("{id:long}")]
    [Authorize(Roles = $"{UserRole.Coach},{UserRole.Admin},{UserRole.SuperAdmin}")]
    public async Task<IActionResult> Update(long id, [FromBody] UpdateWorkoutPlanRequest request, CancellationToken ct)
    {
        var r = await _service.UpdateAsync(id, request, ct);
        return r.Succeeded ? Ok(r.Data) : NotFound(new { r.Error });
    }

    [HttpDelete("{id:long}")]
    [Authorize(Roles = $"{UserRole.Coach},{UserRole.Admin},{UserRole.SuperAdmin}")]
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        var r = await _service.DeleteAsync(id, ct);
        return r.Succeeded ? NoContent() : NotFound(new { r.Error });
    }

    [HttpPost("log")]
    public async Task<IActionResult> LogExercise([FromBody] LogExerciseRequest request, CancellationToken ct)
    {
        var r = await _service.LogExerciseAsync(request, ct);
        return r.Succeeded ? NoContent() : BadRequest(new { r.Error });
    }

    // ---------- WorkoutDay endpoints ----------

    [HttpGet("days")]
    public async Task<IActionResult> GetDays([FromQuery] WorkoutDayQuery query, CancellationToken ct)
        => Ok(await _service.GetDaysAsync(query, ct));

    [HttpGet("days/{id:long}")]
    public async Task<IActionResult> GetDay(long id, CancellationToken ct)
    {
        var r = await _service.GetDayByIdAsync(id, ct);
        return r.Succeeded ? Ok(r.Data) : NotFound(new { r.Error });
    }

    [HttpPost("days")]
    [Authorize(Roles = $"{UserRole.Coach},{UserRole.Admin},{UserRole.SuperAdmin}")]
    public async Task<IActionResult> CreateDay([FromBody] CreateDayRequest request, CancellationToken ct)
    {
        var r = await _service.CreateDayAsync(request, ct);
        return r.Succeeded ? Ok(r.Data) : BadRequest(new { r.Error });
    }

    [HttpPut("days/{id:long}")]
    [Authorize(Roles = $"{UserRole.Coach},{UserRole.Admin},{UserRole.SuperAdmin}")]
    public async Task<IActionResult> UpdateDay(long id, [FromBody] UpdateDayRequest request, CancellationToken ct)
    {
        var r = await _service.UpdateDayAsync(id, request, ct);
        return r.Succeeded ? Ok(r.Data) : BadRequest(new { r.Error });
    }

    [HttpDelete("days/{id:long}")]
    [Authorize(Roles = $"{UserRole.Coach},{UserRole.Admin},{UserRole.SuperAdmin}")]
    public async Task<IActionResult> DeleteDay(long id, CancellationToken ct)
    {
        var r = await _service.DeleteDayAsync(id, ct);
        return r.Succeeded ? NoContent() : BadRequest(new { r.Error });
    }

    // ---------- WorkoutExercise (per-day exercise line) endpoints ----------

    [HttpGet("exercises")]
    public async Task<IActionResult> GetExerciseLines([FromQuery] WorkoutExerciseQuery query, CancellationToken ct)
        => Ok(await _service.GetExerciseLinesAsync(query, ct));

    [HttpGet("exercises/{id:long}")]
    public async Task<IActionResult> GetExerciseLine(long id, CancellationToken ct)
    {
        var r = await _service.GetExerciseLineByIdAsync(id, ct);
        return r.Succeeded ? Ok(r.Data) : NotFound(new { r.Error });
    }

    [HttpPost("exercises")]
    [Authorize(Roles = $"{UserRole.Coach},{UserRole.Admin},{UserRole.SuperAdmin}")]
    public async Task<IActionResult> CreateExerciseLine([FromBody] CreateExerciseLineRequest request, CancellationToken ct)
    {
        var r = await _service.CreateExerciseLineAsync(request, ct);
        return r.Succeeded ? Ok(r.Data) : BadRequest(new { r.Error });
    }

    [HttpPut("exercises/{id:long}")]
    [Authorize(Roles = $"{UserRole.Coach},{UserRole.Admin},{UserRole.SuperAdmin}")]
    public async Task<IActionResult> UpdateExerciseLine(long id, [FromBody] UpdateExerciseLineRequest request, CancellationToken ct)
    {
        var r = await _service.UpdateExerciseLineAsync(id, request, ct);
        return r.Succeeded ? Ok(r.Data) : BadRequest(new { r.Error });
    }

    [HttpDelete("exercises/{id:long}")]
    [Authorize(Roles = $"{UserRole.Coach},{UserRole.Admin},{UserRole.SuperAdmin}")]
    public async Task<IActionResult> DeleteExerciseLine(long id, CancellationToken ct)
    {
        var r = await _service.DeleteExerciseLineAsync(id, ct);
        return r.Succeeded ? NoContent() : BadRequest(new { r.Error });
    }

    // ---------- Trainee per-set workflow ----------

    /// <summary>Fetch a trainee's view of a workout day — prescribed sets merged with prior history + today's actuals.</summary>
    [HttpGet("trainee/day/{dayId:long}")]
    [Authorize(Roles = UserRole.Trainee)]
    public async Task<IActionResult> GetTraineeDay(long dayId, CancellationToken ct)
    {
        var r = await _service.GetTraineeDayAsync(dayId, ct);
        return r.Succeeded ? Ok(r.Data) : BadRequest(new { r.Error });
    }

    /// <summary>Log (or update today's log of) a single set's actual weight + reps.</summary>
    [HttpPost("trainee/log-set")]
    [Authorize(Roles = UserRole.Trainee)]
    public async Task<IActionResult> LogSet([FromBody] LogSetRequest request, CancellationToken ct)
    {
        var r = await _service.LogSetAsync(request, ct);
        return r.Succeeded ? Ok(r.Data) : BadRequest(new { r.Error });
    }

    /// <summary>
    /// Trainee workout history — one entry per calendar date the trainee logged
    /// any set on, newest first. Look-back clamped to [1, 365] days.
    /// </summary>
    [HttpGet("trainee/history")]
    [Authorize(Roles = UserRole.Trainee)]
    public async Task<IActionResult> GetMyHistory([FromQuery] int days = 30, CancellationToken ct = default)
    {
        var r = await _service.GetMyHistoryAsync(days, ct);
        return r.Succeeded ? Ok(r.Data) : BadRequest(new { r.Error });
    }
}
