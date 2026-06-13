using FitX.Application.AI;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FitX.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/ai")]
public class AiController : ControllerBase
{
    private readonly IAiService _ai;
    public AiController(IAiService ai) => _ai = ai;

    /// <summary>
    /// Generate a workout plan from the trainee's latest assessment (or a specific one).
    /// Saves a new <c>WorkoutPlan</c> + days + exercise lines and returns the structured AI output.
    /// </summary>
    [HttpPost("generate-workout")]
    public async Task<IActionResult> GenerateWorkout([FromBody] GenerateRequest request, CancellationToken ct)
    {
        var r = await _ai.GenerateWorkoutAsync(request ?? new GenerateRequest(), ct);
        return r.Succeeded ? Ok(r.Data) : BadRequest(new { r.Error });
    }

    /// <summary>
    /// Calculate BMR + TDEE deterministically, ask the AI to assemble meals,
    /// and persist a <c>MealPlan</c> + meals + items.
    /// </summary>
    [HttpPost("generate-nutrition")]
    public async Task<IActionResult> GenerateNutrition([FromBody] GenerateNutritionRequest request, CancellationToken ct)
    {
        var r = await _ai.GenerateNutritionAsync(request ?? new GenerateNutritionRequest(), ct);
        return r.Succeeded ? Ok(r.Data) : BadRequest(new { r.Error });
    }
}
