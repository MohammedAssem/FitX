using System;
using System.Collections.Generic;

namespace FitX.Domain.Entities;

public partial class ProgressLog
{
    public long Id { get; set; }

    public long GymId { get; set; }

    public long TraineeId { get; set; }

    public decimal? Weight { get; set; }

    public decimal? BodyFatPercentage { get; set; }

    public decimal? Chest { get; set; }

    public decimal? Waist { get; set; }

    public decimal? Arm { get; set; }

    public string? Notes { get; set; }

    public DateTime LoggedAt { get; set; }

    public virtual Gym Gym { get; set; } = null!;

    public virtual Trainee Trainee { get; set; } = null!;
}

