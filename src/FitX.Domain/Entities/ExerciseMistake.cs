namespace FitX.Domain.Entities;

/// <summary>
/// A common mistake / pitfall associated with an exercise (e.g. "Don't flare your elbows").
/// </summary>
public partial class ExerciseMistake
{
    public long Id { get; set; }
    public long ExerciseId { get; set; }
    public string? Mistake { get; set; }

    public virtual Exercise Exercise { get; set; } = null!;
}
