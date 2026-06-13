using System;
using System.Collections.Generic;

namespace FitX.Domain.Entities;

public partial class Payment
{
    public long Id { get; set; }

    public long SubscriptionId { get; set; }

    public decimal Amount { get; set; }

    public int PaymentMethod { get; set; }

    public DateTime PaidAt { get; set; }

    public virtual Subscription Subscription { get; set; } = null!;
}

