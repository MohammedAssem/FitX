using System;
using System.Collections.Generic;

namespace FitX.Domain.Entities;

public partial class Coach
{
    public long Id { get; set; }

    public long GymId { get; set; }

    public long UserId { get; set; }

    public string? Bio { get; set; }

    public int? ExperienceYears { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual ICollection<DietPlan> DietPlans { get; set; } = new List<DietPlan>();

    public virtual Gym Gym { get; set; } = null!;

    public virtual Users User { get; set; } = null!;

    public virtual ICollection<WorkoutPlan> WorkoutPlans { get; set; } = new List<WorkoutPlan>();
}

