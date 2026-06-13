using System.ComponentModel.DataAnnotations;

namespace FitX.Application.DTOs.Exercise;

public class ExerciseDto
{
    public long Id { get; set; }
    public string Name { get; set; } = default!;
    public string? Description { get; set; }
    public string? TargetMuscle { get; set; }
    /// <summary>Free-text difficulty label (e.g. "Beginner", "Intermediate", "Advanced").</summary>
    public string? DifficultyLevel { get; set; }
    public string? VideoUrl { get; set; }
    public string? ImageUrl { get; set; }
    public DateTime CreatedAt { get; set; }

    // Additional schema (FitDb 2026-05-14)
    public string? ArabicName { get; set; }
    public string? Equipment { get; set; }
    public string? SetsCount { get; set; }
    public string? Reps { get; set; }
    public string? RestTime { get; set; }
    public int? CaloriesBurned { get; set; }
    public string? ExerciseType { get; set; }
    public bool? IsFeatured { get; set; }
    public bool? IsActive { get; set; }

    public List<ExerciseStepDto> Steps { get; set; } = new();
    public List<ExerciseBenefitDto> Benefits { get; set; } = new();
    public List<ExerciseMistakeDto> Mistakes { get; set; } = new();
}

public class ExerciseStepDto
{
    public long Id { get; set; }
    public int? StepNumber { get; set; }
    public string? Description { get; set; }
}

public class ExerciseBenefitDto
{
    public long Id { get; set; }
    public string? Benefit { get; set; }
}

public class ExerciseMistakeDto
{
    public long Id { get; set; }
    public string? Mistake { get; set; }
}

public class CreateExerciseRequest
{
    [Required] public string Name { get; set; } = default!;
    public string? Description { get; set; }
    public string? TargetMuscle { get; set; }
    public string? DifficultyLevel { get; set; } = "Beginner";
    public string? VideoUrl { get; set; }
    public string? ImageUrl { get; set; }

    public string? ArabicName { get; set; }
    public string? Equipment { get; set; }
    public string? SetsCount { get; set; }
    public string? Reps { get; set; }
    public string? RestTime { get; set; }
    public int? CaloriesBurned { get; set; }
    public string? ExerciseType { get; set; }
    public bool? IsFeatured { get; set; }
    public bool? IsActive { get; set; } = true;

    public List<ExerciseStepInput> Steps { get; set; } = new();
    public List<ExerciseBenefitInput> Benefits { get; set; } = new();
    public List<ExerciseMistakeInput> Mistakes { get; set; } = new();
}

public class UpdateExerciseRequest
{
    [Required] public string Name { get; set; } = default!;
    public string? Description { get; set; }
    public string? TargetMuscle { get; set; }
    public string? DifficultyLevel { get; set; }
    public string? VideoUrl { get; set; }
    public string? ImageUrl { get; set; }

    public string? ArabicName { get; set; }
    public string? Equipment { get; set; }
    public string? SetsCount { get; set; }
    public string? Reps { get; set; }
    public string? RestTime { get; set; }
    public int? CaloriesBurned { get; set; }
    public string? ExerciseType { get; set; }
    public bool? IsFeatured { get; set; }
    public bool? IsActive { get; set; }

    /// <summary>If non-null, replaces all existing steps with this list (in order).</summary>
    public List<ExerciseStepInput>? Steps { get; set; }
    /// <summary>If non-null, replaces all existing benefits with this list.</summary>
    public List<ExerciseBenefitInput>? Benefits { get; set; }
    /// <summary>If non-null, replaces all existing mistakes with this list.</summary>
    public List<ExerciseMistakeInput>? Mistakes { get; set; }
}

public class ExerciseStepInput
{
    public int? StepNumber { get; set; }
    public string? Description { get; set; }
}

public class ExerciseBenefitInput
{
    public string? Benefit { get; set; }
}

public class ExerciseMistakeInput
{
    public string? Mistake { get; set; }
}
