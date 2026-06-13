namespace FitX.Domain.Entities;

/// <summary>One ingredient/food line inside a <see cref="Meal"/>.</summary>
public partial class MealItem
{
    public long Id { get; set; }
    public long MealId { get; set; }

    public string FoodName { get; set; } = null!;
    public decimal Quantity { get; set; }
    public string Unit { get; set; } = null!;        // gram / piece / cup
    public int? Calories { get; set; }
    public decimal? Protein { get; set; }
    public decimal? Carbs { get; set; }
    public decimal? Fat { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual Meal Meal { get; set; } = null!;
}
