using System;
using System.Collections.Generic;

namespace FitX.Domain.Entities;

public partial class Trainee
{
    public long Id { get; set; }

    public long GymId { get; set; }

    public long UserId { get; set; }

    public decimal? Height { get; set; }

    public decimal? Weight { get; set; }

    public string? Goal { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual ICollection<Attendance> Attendances { get; set; } = new List<Attendance>();

    public virtual ICollection<DietPlan> DietPlans { get; set; } = new List<DietPlan>();

    public virtual ICollection<ExerciseLog> ExerciseLogs { get; set; } = new List<ExerciseLog>();

    public virtual Gym Gym { get; set; } = null!;

    public virtual ICollection<ProgressLog> ProgressLogs { get; set; } = new List<ProgressLog>();

    public virtual ICollection<Subscription> Subscriptions { get; set; } = new List<Subscription>();

    public virtual Users User { get; set; } = null!;

    public virtual ICollection<WorkoutPlan> WorkoutPlans { get; set; } = new List<WorkoutPlan>();
}

