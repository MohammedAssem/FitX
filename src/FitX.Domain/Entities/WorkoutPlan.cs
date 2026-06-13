using System;
using System.Collections.Generic;

namespace FitX.Domain.Entities;

public partial class WorkoutPlan
{
    public long Id { get; set; }

    public long GymId { get; set; }

    public long CoachId { get; set; }

    public long TraineeId { get; set; }

    public string Title { get; set; } = null!;

    public string? Notes { get; set; }

    public DateOnly? StartDate { get; set; }

    public DateOnly? EndDate { get; set; }

    public bool IsTemplate { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual Coach Coach { get; set; } = null!;

    public virtual Gym Gym { get; set; } = null!;

    public virtual Trainee Trainee { get; set; } = null!;

    public virtual ICollection<WorkoutDay> WorkoutDays { get; set; } = new List<WorkoutDay>();
}

