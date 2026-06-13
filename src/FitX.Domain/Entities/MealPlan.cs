namespace FitX.Domain.Entities;

/// <summary>
/// AI-generated (or coach-authored) nutrition plan for a user.
/// Parent of <see cref="Meal"/>s. Calorie/macros are the daily target.
/// </summary>
public partial class MealPlan
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public long GymId { get; set; }
    public long? AssessmentId { get; set; }

    public string PlanName { get; set; } = null!;
    public string Goal { get; set; } = null!;     // "Lose Weight" / "Build Muscle" / "Maintain"

    public int DailyCalories { get; set; }
    public decimal? ProteinGrams { get; set; }
    public decimal? CarbsGrams { get; set; }
    public decimal? FatGrams { get; set; }
    public decimal? WaterLiters { get; set; }

    public string? Notes { get; set; }
    public bool IsAiGenerated { get; set; } = true;
    public bool IsActive { get; set; } = true;

    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public virtual Users User { get; set; } = null!;
    public virtual Assessment? Assessment { get; set; }
    public virtual ICollection<Meal> Meals { get; set; } = new List<Meal>();
}
