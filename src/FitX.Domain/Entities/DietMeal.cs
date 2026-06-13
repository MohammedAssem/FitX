using System;
using System.Collections.Generic;

namespace FitX.Domain.Entities;

public partial class DietMeal
{
    public long Id { get; set; }

    public long DietPlanId { get; set; }

    public string? MealName { get; set; }

    public int? Calories { get; set; }

    public decimal? Protein { get; set; }

    public decimal? Carbs { get; set; }

    public decimal? Fats { get; set; }

    public string? Notes { get; set; }

    public virtual DietPlan DietPlan { get; set; } = null!;
}

