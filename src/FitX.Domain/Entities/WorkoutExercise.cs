using System;
using System.Collections.Generic;

namespace FitX.Domain.Entities;

public partial class WorkoutExercise
{
    public long Id { get; set; }

    public long WorkoutDayId { get; set; }

    public long ExerciseId { get; set; }

    public int Sets { get; set; }

    public int Reps { get; set; }

    public decimal? Weight { get; set; }

    public int? RestSeconds { get; set; }

    public string? Notes { get; set; }

    public int SortOrder { get; set; }

    // === Tracking columns (FitDb 2026-05-14) ===
    public bool? IsCompleted { get; set; }
    public int? ActualSets { get; set; }
    public int? ActualReps { get; set; }
    public decimal? ActualWeight { get; set; }
    /// <summary>Free-text status ("Pending", "InProgress", "Done", "Skipped", ...).</summary>
    public string? Status { get; set; }
    public int? DurationSeconds { get; set; }

    public virtual Exercise Exercise { get; set; } = null!;

    public virtual ICollection<ExerciseLog> ExerciseLogs { get; set; } = new List<ExerciseLog>();

    public virtual WorkoutDay WorkoutDay { get; set; } = null!;

    /// <summary>Coach's per-set prescription. Empty = use the single <see cref="Weight"/> for all <see cref="Sets"/> sets.</summary>
    public virtual ICollection<WorkoutExerciseSet> SetTargets { get; set; } = new List<WorkoutExerciseSet>();

    /// <summary>Trainee's per-set actual logs (across all sessions).</summary>
    public virtual ICollection<WorkoutExerciseSetLog> SetLogs { get; set; } = new List<WorkoutExerciseSetLog>();
}
