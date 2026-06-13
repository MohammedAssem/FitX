using System;
using System.Collections.Generic;

namespace FitX.Domain.Entities;

public partial class Exercise
{
    public long Id { get; set; }

    public string Name { get; set; } = null!;

    public string? Description { get; set; }

    public string? TargetMuscle { get; set; }

    /// <summary>
    /// Free-text difficulty label (Beginner / Intermediate / Advanced / Pro / Elite or any custom label).
    /// Stored as nvarchar(100) in the DB.
    /// </summary>
    public string? DifficultyLevel { get; set; }

    public string? VideoUrl { get; set; }

    public string? ImageUrl { get; set; }

    public DateTime CreatedAt { get; set; }

    // === Added columns (FitDb 2026-05-14) ===
    public string? ArabicName { get; set; }
    public string? Equipment { get; set; }
    public string? SetsCount { get; set; }
    public string? Reps { get; set; }
    public string? RestTime { get; set; }
    public int? CaloriesBurned { get; set; }
    public string? ExerciseType { get; set; }
    public bool? IsFeatured { get; set; }
    public bool? IsActive { get; set; }

    // === Children ===
    public virtual ICollection<WorkoutExercise> WorkoutExercises { get; set; } = new List<WorkoutExercise>();
    public virtual ICollection<ExerciseStep> ExerciseSteps { get; set; } = new List<ExerciseStep>();
    public virtual ICollection<ExerciseBenefit> ExerciseBenefits { get; set; } = new List<ExerciseBenefit>();
    public virtual ICollection<ExerciseMistake> ExerciseMistakes { get; set; } = new List<ExerciseMistake>();
}
