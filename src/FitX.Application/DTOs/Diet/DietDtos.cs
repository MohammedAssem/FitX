using System.ComponentModel.DataAnnotations;

namespace FitX.Application.DTOs.Diet;

public class DietPlanDto
{
    public long Id { get; set; }
    public long CoachId { get; set; }
    public long TraineeId { get; set; }
    public string? TraineeName { get; set; }
    public string? Title { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<DietMealDto> Meals { get; set; } = new();
}

public class DietMealDto
{
    public long Id { get; set; }
    public string? MealName { get; set; }
    public int? Calories { get; set; }
    public decimal? Protein { get; set; }
    public decimal? Carbs { get; set; }
    public decimal? Fats { get; set; }
    public string? Notes { get; set; }
}

public class CreateDietPlanRequest
{
    [Required] public long TraineeId { get; set; }
    [Required] public string Title { get; set; } = default!;
    public string? Notes { get; set; }
    public List<DietMealDto> Meals { get; set; } = new();
}
