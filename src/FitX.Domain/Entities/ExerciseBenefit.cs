namespace FitX.Domain.Entities;

/// <summary>
/// A single benefit / outcome line associated with an exercise (e.g. "Builds shoulder stability").
/// </summary>
public partial class ExerciseBenefit
{
    public long Id { get; set; }
    public long ExerciseId { get; set; }
    public string? Benefit { get; set; }

    public virtual Exercise Exercise { get; set; } = null!;
}
