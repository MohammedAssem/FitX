namespace FitX.Domain.Entities;

/// <summary>
/// An ordered "how-to" step for performing an exercise. Children of <see cref="Exercise"/>.
/// </summary>
public partial class ExerciseStep
{
    public long Id { get; set; }
    public long ExerciseId { get; set; }
    public int? StepNumber { get; set; }
    public string? Description { get; set; }

    public virtual Exercise Exercise { get; set; } = null!;
}
