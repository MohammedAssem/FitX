using System.ComponentModel.DataAnnotations;
using FitX.Application.Common;

namespace FitX.Application.DTOs.Nutrition;

public class MealPlanDto
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public string? UserFullName { get; set; }
    public long GymId { get; set; }
    public string? GymName { get; set; }
    public long? AssessmentId { get; set; }

    public string PlanName { get; set; } = default!;
    public string Goal { get; set; } = default!;
    public int DailyCalories { get; set; }
    public decimal? ProteinGrams { get; set; }
    public decimal? CarbsGrams { get; set; }
    public decimal? FatGrams { get; set; }
    public decimal? WaterLiters { get; set; }
    public string? Notes { get; set; }
    public bool IsAiGenerated { get; set; }
    public bool IsActive { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public List<MealDto> Meals { get; set; } = new();
}

public class MealDto
{
    public long Id { get; set; }
    public string MealType { get; set; } = default!;
    public string MealName { get; set; } = default!;
    public string? Description { get; set; }
    public int Calories { get; set; }
    public decimal? Protein { get; set; }
    public decimal? Carbs { get; set; }
    public decimal? Fat { get; set; }
    public TimeOnly? MealTime { get; set; }
    public string? ImageUrl { get; set; }
    public bool IsRecommended { get; set; }
    public int SortOrder { get; set; }
    public List<MealItemDto> Items { get; set; } = new();
}

public class MealItemDto
{
    public long Id { get; set; }
    public string FoodName { get; set; } = default!;
    public decimal Quantity { get; set; }
    public string Unit { get; set; } = default!;
    public int? Calories { get; set; }
    public decimal? Protein { get; set; }
    public decimal? Carbs { get; set; }
    public decimal? Fat { get; set; }
}

public class MealPlanListItemDto
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public string? UserFullName { get; set; }
    public long GymId { get; set; }
    public string? GymName { get; set; }
    public string PlanName { get; set; } = default!;
    public string Goal { get; set; } = default!;
    public int DailyCalories { get; set; }
    public bool IsAiGenerated { get; set; }
    public bool IsActive { get; set; }
    public int MealCount { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class MealPlanQuery : PageQuery
{
    public long? UserId { get; set; }
    public long? GymId { get; set; }
    public string? Goal { get; set; }
    public bool? IsActive { get; set; }
}

public class DailyTrackingDto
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
}

public class UpsertDailyTrackingRequest
{
    /// <summary>Optional — defaults to today (UTC) when omitted.</summary>
    public DateOnly? TrackingDate { get; set; }
    public long? MealPlanId { get; set; }

    [Range(0, 10000)] public int? TotalCalories { get; set; }
    [Range(typeof(decimal), "0", "1000")] public decimal? TotalProtein { get; set; }
    [Range(typeof(decimal), "0", "1000")] public decimal? TotalCarbs { get; set; }
    [Range(typeof(decimal), "0", "1000")] public decimal? TotalFat { get; set; }
    [Range(typeof(decimal), "0", "20")] public decimal? WaterIntakeLiters { get; set; }
    [MaxLength(2000)] public string? Notes { get; set; }
}
