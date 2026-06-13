using System;
using System.Collections.Generic;

namespace FitX.Domain.Entities;

public partial class DietPlan
{
    public long Id { get; set; }

    public long GymId { get; set; }

    public long CoachId { get; set; }

    public long TraineeId { get; set; }

    public string? Title { get; set; }

    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual Coach Coach { get; set; } = null!;

    public virtual ICollection<DietMeal> DietMeals { get; set; } = new List<DietMeal>();

    public virtual Gym Gym { get; set; } = null!;

    public virtual Trainee Trainee { get; set; } = null!;
}

