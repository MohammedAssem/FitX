namespace FitX.Domain.Entities;

/// <summary>
/// One-time fitness intake form filled by a trainee right after registration
/// (and editable by coaches/admins later). Stored snapshot of body stats +
/// training preferences. The trainee's *current* body stats live on
/// <see cref="Users"/>; Assessment is the intake record at that point in time.
/// </summary>
public partial class Assessment
{
    public long Id { get; set; }
    public long UserId { get; set; }

    // Training preferences
    public int WorkoutDaysPerWeek { get; set; }
    public string WorkoutPlace { get; set; } = null!;          // "Gym", "Home", "Outdoor", ...
    public bool HasEquipment { get; set; }
    public string? EquipmentDetails { get; set; }

    // Health & lifestyle
    public bool HasInjuries { get; set; }
    public string? InjuryDetails { get; set; }
    public string? DietType { get; set; }                       // "High Protein", "Vegetarian", "Keto", ...
    public decimal? SleepHours { get; set; }                    // decimal(4,2)
    public string ActivityLevel { get; set; } = null!;          // "Low", "Medium", "High", ...

    // Goals & experience
    public string? FitnessGoal { get; set; }                    // "Build Muscle", "Lose Fat", ...
    public string? ExperienceLevel { get; set; }                // "Beginner" / "Intermediate" / "Advanced" / "Pro"

    // Body stats (decimals on this table — Users.Height/Weight are ints)
    public decimal? CurrentWeight { get; set; }
    public decimal? TargetWeight { get; set; }
    public decimal? Height { get; set; }
    public int? Age { get; set; }
    public string? Gender { get; set; }

    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public virtual Users User { get; set; } = null!;
}
