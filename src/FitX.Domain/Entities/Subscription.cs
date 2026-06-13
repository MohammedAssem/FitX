using System;
using System.Collections.Generic;

namespace FitX.Domain.Entities;

public partial class Subscription
{
    public long Id { get; set; }

    public long GymId { get; set; }

    public long TraineeId { get; set; }

    public DateOnly StartDate { get; set; }

    public DateOnly EndDate { get; set; }

    public decimal? Price { get; set; }
    /// <summary>ISO 4217 three-letter currency code (e.g. "USD", "EGP", "EUR").</summary>
    public string Currency { get; set; } = "USD";

    public int Status { get; set; }

    public virtual Gym Gym { get; set; } = null!;

    public virtual ICollection<Payment> Payments { get; set; } = new List<Payment>();

    public virtual Trainee Trainee { get; set; } = null!;
}

