using FitX.Application.Common;

namespace FitX.Application.AI;

public interface IAiService
{
    /// <summary>Generate + persist a workout plan. Uses the trainee's latest assessment when no id is supplied.</summary>
    Task<Result<WorkoutGenerationResult>> GenerateWorkoutAsync(GenerateRequest request, CancellationToken ct = default);

    /// <summary>Calculate BMR/TDEE/macros, ask the AI for meals, persist as a <c>MealPlan</c>.</summary>
    Task<Result<NutritionGenerationResult>> GenerateNutritionAsync(GenerateNutritionRequest request, CancellationToken ct = default);
}
