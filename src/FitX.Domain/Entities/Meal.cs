namespace FitX.Domain.Entities;

/// <summary>One meal slot inside a <see cref="MealPlan"/> — e.g. "Breakfast".</summary>
public partial class Meal
{
    public long Id { get; set; }
    public long MealPlanId { get; set; }

    public string MealType { get; set; } = null!;    // Breakfast / Lunch / Dinner / Snack
    public string MealName { get; set; } = null!;
    public string? Description { get; set; }
    public int Calories { get; set; }
    public decimal? Protein { get; set; }
    public decimal? Carbs { get; set; }
    public decimal? Fat { get; set; }

    public TimeOnly? MealTime { get; set; }
    public string? ImageUrl { get; set; }

    public bool IsRecommended { get; set; } = true;
    public int SortOrder { get; set; } = 1;
    public DateTime CreatedAt { get; set; }

    public virtual MealPlan MealPlan { get; set; } = null!;
    public virtual ICollection<MealItem> Items { get; set; } = new List<MealItem>();
}
