namespace FitX.Domain.Entities;

/// <summary>
/// Coach's per-set prescription for a <see cref="WorkoutExercise"/>.
/// When no rows exist for a workout exercise, the trainee falls back to the
/// single <c>Weight</c> on <c>WorkoutExercise</c> repeated <c>Sets</c> times.
/// </summary>
public partial class WorkoutExerciseSet
{
    public long Id { get; set; }
    public long WorkoutExerciseId { get; set; }
    public int SetNumber { get; set; }
    public int? TargetReps { get; set; }
    public decimal? TargetWeight { get; set; }
    public string? Notes { get; set; }

    public virtual WorkoutExercise WorkoutExercise { get; set; } = null!;
}
