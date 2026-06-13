using System.ComponentModel.DataAnnotations;
using FitX.Application.Common;

namespace FitX.Application.DTOs.Assessment;

public class AssessmentDto
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public string? UserFullName { get; set; }
    public string? UserPhone { get; set; }
    public string? UserEmail { get; set; }
    public long? GymId { get; set; }
    public string? GymName { get; set; }

    public int WorkoutDaysPerWeek { get; set; }
    public string WorkoutPlace { get; set; } = default!;
    public bool HasEquipment { get; set; }
    public string? EquipmentDetails { get; set; }

    public bool HasInjuries { get; set; }
    public string? InjuryDetails { get; set; }
    public string? DietType { get; set; }
    public decimal? SleepHours { get; set; }
    public string ActivityLevel { get; set; } = default!;

    public string? FitnessGoal { get; set; }
    public string? ExperienceLevel { get; set; }

    public decimal? CurrentWeight { get; set; }
    public decimal? TargetWeight { get; set; }
    public decimal? Height { get; set; }
    public int? Age { get; set; }
    public string? Gender { get; set; }

    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

/// <summary>
/// Prefill payload returned by <c>GET /api/assessments/prefill</c>.
/// Combines (a) the caller's most recent assessment if one exists, otherwise
/// (b) values pulled from <c>dbo.Users</c> (age, height, weight, gender,
/// target, experience). Lets the trainee skip retyping what's already on file.
/// </summary>
public class AssessmentPrefillDto
{
    /// <summary>True when an existing assessment was found — caller can flip to "update" mode.</summary>
    public bool HasExistingAssessment { get; set; }
    public long? ExistingAssessmentId { get; set; }

    public int? Age { get; set; }
    public decimal? Height { get; set; }
    public decimal? CurrentWeight { get; set; }
    public decimal? TargetWeight { get; set; }
    public string? Gender { get; set; }
    public string? FitnessGoal { get; set; }
    public string? ExperienceLevel { get; set; }

    public int? WorkoutDaysPerWeek { get; set; }
    public string? WorkoutPlace { get; set; }
    public bool? HasEquipment { get; set; }
    public string? EquipmentDetails { get; set; }
    public bool? HasInjuries { get; set; }
    public string? InjuryDetails { get; set; }
    public string? DietType { get; set; }
    public decimal? SleepHours { get; set; }
    public string? ActivityLevel { get; set; }
    public string? Notes { get; set; }
}

public class CreateAssessmentRequest
{
    /// <summary>Required for coach/admin creating on behalf of a trainee. Trainees omit it (their own UserId is used).</summary>
    public long? UserId { get; set; }

    [Range(0, 14, ErrorMessage = "Workout days/week must be between 0 and 14.")]
    public int WorkoutDaysPerWeek { get; set; } = 3;

    [Required(ErrorMessage = "Workout place is required.")]
    [MaxLength(100)]
    public string WorkoutPlace { get; set; } = "Gym";

    public bool HasEquipment { get; set; }
    [MaxLength(1000)] public string? EquipmentDetails { get; set; }

    public bool HasInjuries { get; set; }
    [MaxLength(1000)] public string? InjuryDetails { get; set; }
    [MaxLength(200)] public string? DietType { get; set; }

    // Use `typeof(decimal)` overload so the comparison stays in decimal space
    // (the integer overloads truncate through Convert.ChangeType to int and can
    //  cause spurious failures on edge values).
    [Range(typeof(decimal), "0", "24", ErrorMessage = "Sleep hours must be between 0 and 24.")]
    public decimal? SleepHours { get; set; }

    [Required(ErrorMessage = "Activity level is required.")]
    [MaxLength(100)]
    public string ActivityLevel { get; set; } = "Medium";

    [MaxLength(200)] public string? FitnessGoal { get; set; }
    [MaxLength(100)] public string? ExperienceLevel { get; set; }

    [Range(typeof(decimal), "0", "1000", ErrorMessage = "Current weight is out of range.")]
    public decimal? CurrentWeight { get; set; }

    [Range(typeof(decimal), "0", "1000", ErrorMessage = "Target weight is out of range.")]
    public decimal? TargetWeight { get; set; }

    [Range(typeof(decimal), "0", "300", ErrorMessage = "Height is out of range.")]
    public decimal? Height { get; set; }

    [Range(1, 150, ErrorMessage = "Age is out of range.")] public int? Age { get; set; }
    [MaxLength(40)] public string? Gender { get; set; }

    public string? Notes { get; set; }
}

public class UpdateAssessmentRequest : CreateAssessmentRequest { }

public class AssessmentQuery : PageQuery
{
    public long? UserId { get; set; }
    public long? GymId { get; set; }
    public string? FitnessGoal { get; set; }
    public string? ExperienceLevel { get; set; }
}
