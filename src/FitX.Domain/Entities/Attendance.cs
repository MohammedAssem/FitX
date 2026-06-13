using System;
using System.Collections.Generic;

namespace FitX.Domain.Entities;

public partial class Attendance
{
    public long Id { get; set; }

    public long GymId { get; set; }

    public long TraineeId { get; set; }

    public DateTime CheckInTime { get; set; }

    public DateTime? CheckOutTime { get; set; }

    public virtual Gym Gym { get; set; } = null!;

    public virtual Trainee Trainee { get; set; } = null!;
}

