namespace FitX.Application.DTOs.Workout;

/// <summary>
/// One day's worth of completed work for a trainee — one entry per
/// distinct calendar date that has at least one <c>WorkoutExerciseSetLog</c>.
/// </summary>
public class WorkoutSessionHistoryDto
{
    public DateOnly Date { get; set; }
    /// <summary>Total sets logged on this date across all exercises.</summary>
    public int TotalSets { get; set; }
    public int CompletedSets { get; set; }
    /// <summary>Sum of (ActualWeight × ActualReps) over every set with both values.</summary>
    public decimal TotalVolume { get; set; }
    public List<WorkoutExerciseHistoryDto> Exercises { get; set; } = new();
}

public class WorkoutExerciseHistoryDto
{
    public long ExerciseId { get; set; }
    public string ExerciseName { get; set; } = "";
    public string? ImageUrl { get; set; }
    public int SetsCompleted { get; set; }
    public decimal? HeaviestWeight { get; set; }
    public int? BestReps { get; set; }
    public decimal Volume { get; set; }
    public List<SetHistoryDto> Sets { get; set; } = new();
}

public class SetHistoryDto
{
    public int SetNumber { get; set; }
    public int? ActualReps { get; set; }
    public decimal? ActualWeight { get; set; }
    public bool Completed { get; set; }
}
