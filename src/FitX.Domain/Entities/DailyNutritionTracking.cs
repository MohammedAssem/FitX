namespace FitX.Domain.Entities;

/// <summary>
/// One row per user per day. Stores what the trainee actually ate vs the plan.
/// Unique on (UserId, TrackingDate).
/// </summary>
public partial class DailyNutritionTracking
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public long? MealPlanId { get; set; }
    public DateOnly TrackingDate { get; set; }

    public int? TotalCalories { get; set; }
    public decimal? TotalProtein { get; set; }
    public decimal? TotalCarbs { get; set; }
    public decimal? TotalFat { get; set; }
    public decimal? WaterIntakeLiters { get; set; }
    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual Users User { get; set; } = null!;
    public virtual MealPlan? MealPlan { get; set; }
}
