using System;
using System.Collections.Generic;

namespace FitX.Domain.Entities;

public partial class Gym
{
    public long Id { get; set; }

    public string Name { get; set; } = null!;

    public string Slug { get; set; } = null!;

    public string? PhoneNumber { get; set; }

    public string? Address { get; set; }

    public string? LogoUrl { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public int? CountUsers { get; set; }

    public DateTime? StartDate { get; set; }

    public DateTime? EndDate { get; set; }

    /// <summary>
    /// Inline (base64 or raw text) logo storage. Use <see cref="LogoUrl"/> for an uploaded image URL;
    /// this column exists for legacy/embedded representations.
    /// </summary>
    public string? Logo { get; set; }

    public virtual ICollection<Attendance> Attendances { get; set; } = new List<Attendance>();

    public virtual ICollection<Coach> Coaches { get; set; } = new List<Coach>();

    public virtual ICollection<DietPlan> DietPlans { get; set; } = new List<DietPlan>();

    public virtual ICollection<ExerciseLog> ExerciseLogs { get; set; } = new List<ExerciseLog>();

    public virtual ICollection<ProgressLog> ProgressLogs { get; set; } = new List<ProgressLog>();

    public virtual ICollection<Subscription> Subscriptions { get; set; } = new List<Subscription>();

    public virtual ICollection<Trainee> Trainees { get; set; } = new List<Trainee>();

    public virtual ICollection<Users> Users { get; set; } = new List<Users>();

    public virtual ICollection<WorkoutPlan> WorkoutPlans { get; set; } = new List<WorkoutPlan>();
}

