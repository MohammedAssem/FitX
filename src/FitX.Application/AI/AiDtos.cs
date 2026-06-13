using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace FitX.Application.AI;

// ============================================================
// AI request inputs (sent FROM the client TO our API)
// ============================================================

public class GenerateRequest
{
    /// <summary>Source assessment. If null, we use the trainee's most recent.</summary>
    public long? AssessmentId { get; set; }
}

public class GenerateNutritionRequest : GenerateRequest
{
    /// <summary>"Low" / "Medium" / "High" — drives ingredient choices.</summary>
    [MaxLength(50)] public string? Budget { get; set; } = "Medium";

    /// <summary>Free text: "Mediterranean, halal, no pork" / "Vegan" / etc.</summary>
    [MaxLength(200)] public string? FoodType { get; set; }
}

// ============================================================
// AI structured JSON contracts (what the LLM must return)
// ============================================================

public class AiWorkoutPlan
{
    [JsonPropertyName("title")] public string Title { get; set; } = "";
    [JsonPropertyName("titleAr")] public string? TitleAr { get; set; }
    [JsonPropertyName("daysPerWeek")] public int DaysPerWeek { get; set; }
    [JsonPropertyName("days")] public List<AiWorkoutDay> Days { get; set; } = new();
}

public class AiWorkoutDay
{
    [JsonPropertyName("dayName")] public string DayName { get; set; } = "";
    [JsonPropertyName("dayNameAr")] public string? DayNameAr { get; set; }
    [JsonPropertyName("sortOrder")] public int SortOrder { get; set; }
    [JsonPropertyName("exercises")] public List<AiWorkoutExercise> Exercises { get; set; } = new();
}

public class AiWorkoutExercise
{
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("nameAr")] public string? NameAr { get; set; }
    [JsonPropertyName("targetMuscle")] public string? TargetMuscle { get; set; }
    [JsonPropertyName("equipment")] public string? Equipment { get; set; }
    [JsonPropertyName("sets")] public int Sets { get; set; }
    [JsonPropertyName("reps")] public string? Reps { get; set; }
    [JsonPropertyName("weightKg")] public decimal? WeightKg { get; set; }
    [JsonPropertyName("restSeconds")] public int? RestSeconds { get; set; }
    [JsonPropertyName("difficulty")] public string? Difficulty { get; set; }
    [JsonPropertyName("mediaUrl")] public string? MediaUrl { get; set; }
    [JsonPropertyName("descriptionEn")] public string? DescriptionEn { get; set; }
    [JsonPropertyName("descriptionAr")] public string? DescriptionAr { get; set; }
}

public class AiMealPlan
{
    [JsonPropertyName("planName")] public string PlanName { get; set; } = "";
    [JsonPropertyName("planNameAr")] public string? PlanNameAr { get; set; }
    [JsonPropertyName("waterLiters")] public decimal? WaterLiters { get; set; }
    [JsonPropertyName("notes")] public string? Notes { get; set; }
    [JsonPropertyName("meals")] public List<AiMeal> Meals { get; set; } = new();
}

public class AiMeal
{
    [JsonPropertyName("mealType")] public string MealType { get; set; } = "";   // Breakfast / Lunch / Dinner / Snack
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("nameAr")] public string? NameAr { get; set; }
    [JsonPropertyName("description")] public string? Description { get; set; }
    [JsonPropertyName("descriptionAr")] public string? DescriptionAr { get; set; }
    [JsonPropertyName("calories")] public int Calories { get; set; }
    [JsonPropertyName("protein")] public decimal? Protein { get; set; }
    [JsonPropertyName("carbs")] public decimal? Carbs { get; set; }
    [JsonPropertyName("fat")] public decimal? Fat { get; set; }
    [JsonPropertyName("mealTime")] public string? MealTime { get; set; }         // "08:00"
    [JsonPropertyName("imageUrl")] public string? ImageUrl { get; set; }
    [JsonPropertyName("items")] public List<AiMealItem> Items { get; set; } = new();
}

public class AiMealItem
{
    [JsonPropertyName("foodName")] public string FoodName { get; set; } = "";
    [JsonPropertyName("quantity")] public decimal Quantity { get; set; } = 100;
    [JsonPropertyName("unit")] public string Unit { get; set; } = "gram";
    [JsonPropertyName("calories")] public int? Calories { get; set; }
    [JsonPropertyName("protein")] public decimal? Protein { get; set; }
    [JsonPropertyName("carbs")] public decimal? Carbs { get; set; }
    [JsonPropertyName("fat")] public decimal? Fat { get; set; }
}

// ============================================================
// Trainer-facing response DTOs (returned from our controller)
// ============================================================

public class NutritionTargets
{
    public int Bmr { get; set; }
    public int TdeeCalories { get; set; }
    public decimal ProteinGrams { get; set; }
    public decimal CarbsGrams { get; set; }
    public decimal FatGrams { get; set; }
    public decimal WaterLiters { get; set; }
    public string ActivityLevel { get; set; } = "Medium";
    public double ActivityFactor { get; set; } = 1.55;
    public string Goal { get; set; } = "Maintain";
}

public class WorkoutGenerationResult
{
    public long WorkoutPlanId { get; set; }
    public string Title { get; set; } = "";
    public int DaysCount { get; set; }
    public int TotalExercises { get; set; }
    public AiWorkoutPlan Ai { get; set; } = new();
}

public class NutritionGenerationResult
{
    public long MealPlanId { get; set; }
    public NutritionTargets Targets { get; set; } = new();
    public AiMealPlan Ai { get; set; } = new();
}
