using System.ComponentModel.DataAnnotations;

namespace FitX.Application.DTOs.Workout;

public class WorkoutPlanDto
{
    public long Id { get; set; }
    public long GymId { get; set; }
    public long CoachId { get; set; }
    public string? CoachName { get; set; }
    public long TraineeId { get; set; }
    public string? TraineeName { get; set; }
    public string Title { get; set; } = default!;
    public string? Notes { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public bool IsTemplate { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<WorkoutDayDto> Days { get; set; } = new();
}

public class WorkoutDayDto
{
    public long Id { get; set; }
    public string DayName { get; set; } = default!;
    public int SortOrder { get; set; }
    public List<WorkoutExerciseDto> Exercises { get; set; } = new();
}

public class WorkoutExerciseDto
{
    public long Id { get; set; }
    public long ExerciseId { get; set; }
    public string ExerciseName { get; set; } = default!;
    public string? ExerciseImageUrl { get; set; }
    public int Sets { get; set; }
    public int Reps { get; set; }
    public decimal? Weight { get; set; }
    public int? RestSeconds { get; set; }
    public string? Notes { get; set; }
    public int SortOrder { get; set; }
}

public class CreateWorkoutPlanRequest
{
    [Required] public string Title { get; set; } = default!;
    public string? Notes { get; set; }
    [Required] public long TraineeId { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public bool IsTemplate { get; set; }
    public List<CreateWorkoutDayRequest> Days { get; set; } = new();
}

public class CreateWorkoutDayRequest
{
    [Required] public string DayName { get; set; } = default!;
    public int SortOrder { get; set; }
    public List<CreateWorkoutExerciseRequest> Exercises { get; set; } = new();
}

public class CreateWorkoutExerciseRequest
{
    [Required] public long ExerciseId { get; set; }
    public int Sets { get; set; } = 3;
    public int Reps { get; set; } = 10;
    public decimal? Weight { get; set; }
    public int? RestSeconds { get; set; }
    public string? Notes { get; set; }
    public int SortOrder { get; set; }
}

public class UpdateWorkoutPlanRequest : CreateWorkoutPlanRequest { }

public class WorkoutDayListItemDto
{
    public long Id { get; set; }
    public long WorkoutPlanId { get; set; }
    public string? PlanTitle { get; set; }
    public long? GymId { get; set; }
    public string? GymName { get; set; }
    public string DayName { get; set; } = default!;
    public int SortOrder { get; set; }
    public int ExerciseCount { get; set; }
}

public class CreateDayRequest
{
    [Required] public long WorkoutPlanId { get; set; }
    [Required, MaxLength(100)] public string DayName { get; set; } = default!;
    public int SortOrder { get; set; }
}

public class UpdateDayRequest
{
    [Required] public long WorkoutPlanId { get; set; }
    [Required, MaxLength(100)] public string DayName { get; set; } = default!;
    public int SortOrder { get; set; }
}

public class WorkoutDayQuery
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? Search { get; set; }
    public long? WorkoutPlanId { get; set; }
}

public class WorkoutExerciseListItemDto
{
    public long Id { get; set; }
    public long WorkoutDayId { get; set; }
    public string? DayName { get; set; }
    public long WorkoutPlanId { get; set; }
    public string? PlanTitle { get; set; }
    public long? GymId { get; set; }
    public string? GymName { get; set; }
    public long ExerciseId { get; set; }
    public string ExerciseName { get; set; } = default!;
    public string? ExerciseImageUrl { get; set; }
    public int Sets { get; set; }
    public int Reps { get; set; }
    public decimal? Weight { get; set; }
    public int? RestSeconds { get; set; }
    public string? Notes { get; set; }
    public int SortOrder { get; set; }

    /// <summary>Per-set prescription. Empty list means "use single <see cref="Weight"/> for all sets".</summary>
    public List<SetTargetDto> SetTargets { get; set; } = new();
}

public class SetTargetDto
{
    public long Id { get; set; }
    public int SetNumber { get; set; }
    public int? TargetReps { get; set; }
    public decimal? TargetWeight { get; set; }
    public string? Notes { get; set; }
}

public class SetTargetInput
{
    public int SetNumber { get; set; }
    public int? TargetReps { get; set; }
    public decimal? TargetWeight { get; set; }
    public string? Notes { get; set; }
}

/// <summary>One actual set logged by a trainee.</summary>
public class SetLogDto
{
    public long Id { get; set; }
    public long WorkoutExerciseId { get; set; }
    public int SetNumber { get; set; }
    public int? ActualReps { get; set; }
    public decimal? ActualWeight { get; set; }
    public bool Completed { get; set; }
    public DateTime LoggedAt { get; set; }
}

public class LogSetRequest
{
    [Required] public long WorkoutExerciseId { get; set; }
    [Required] public int SetNumber { get; set; }
    public int? ActualReps { get; set; }
    public decimal? ActualWeight { get; set; }
    public bool Completed { get; set; } = true;
}

/// <summary>The trainee's view of a single workout exercise for a session.</summary>
public class TraineeExerciseLineDto
{
    public long Id { get; set; }
    public long ExerciseId { get; set; }
    public string ExerciseName { get; set; } = default!;
    public string? ExerciseImageUrl { get; set; }
    public string? Notes { get; set; }
    public int? RestSeconds { get; set; }
    public int SortOrder { get; set; }
    /// <summary>One row per prescribed set — already merged with the latest previous-session log.</summary>
    public List<TraineeSetViewDto> Sets { get; set; } = new();
}

public class TraineeSetViewDto
{
    public int SetNumber { get; set; }
    /// <summary>Coach's target weight for this set (per-set or fallback to single weight).</summary>
    public decimal? TargetWeight { get; set; }
    /// <summary>Coach's target reps for this set.</summary>
    public int? TargetReps { get; set; }
    /// <summary>What the trainee lifted on this set in the most recent prior session (history).</summary>
    public decimal? PreviousWeight { get; set; }
    public int? PreviousReps { get; set; }
    public DateTime? PreviousLoggedAt { get; set; }
    /// <summary>What the trainee already logged for this set in the CURRENT session, if any.</summary>
    public decimal? ActualWeight { get; set; }
    public int? ActualReps { get; set; }
    public bool Completed { get; set; }
}

public class TraineeDayDto
{
    public long WorkoutDayId { get; set; }
    public string DayName { get; set; } = default!;
    public string? PlanTitle { get; set; }
    public List<TraineeExerciseLineDto> Exercises { get; set; } = new();
}

public class CreateExerciseLineRequest
{
    [Required] public long WorkoutDayId { get; set; }
    [Required] public long ExerciseId { get; set; }
    public int Sets { get; set; } = 3;
    public int Reps { get; set; } = 10;
    public decimal? Weight { get; set; }
    public int? RestSeconds { get; set; }
    [MaxLength(500)] public string? Notes { get; set; }
    public int SortOrder { get; set; }
    /// <summary>Optional per-set targets. When non-empty, sets <c>Sets</c> = count and stores individual weights.</summary>
    public List<SetTargetInput>? SetTargets { get; set; }
}

public class UpdateExerciseLineRequest
{
    [Required] public long WorkoutDayId { get; set; }
    [Required] public long ExerciseId { get; set; }
    public int Sets { get; set; }
    public int Reps { get; set; }
    public decimal? Weight { get; set; }
    public int? RestSeconds { get; set; }
    [MaxLength(500)] public string? Notes { get; set; }
    public int SortOrder { get; set; }
    /// <summary>Replace-all per-set targets. Null = leave existing targets untouched. Empty list = clear.</summary>
    public List<SetTargetInput>? SetTargets { get; set; }
}

public class WorkoutExerciseQuery
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? Search { get; set; }
    public long? WorkoutDayId { get; set; }
    public long? WorkoutPlanId { get; set; }
    public long? ExerciseId { get; set; }
}

public class LogExerciseRequest
{
    [Required] public long WorkoutExerciseId { get; set; }
    public int? ActualSets { get; set; }
    public int? ActualReps { get; set; }
    public decimal? ActualWeight { get; set; }
    public bool Completed { get; set; } = true;
}
