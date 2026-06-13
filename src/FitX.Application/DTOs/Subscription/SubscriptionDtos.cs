using System.ComponentModel.DataAnnotations;

namespace FitX.Application.DTOs.Subscription;

public class SubscriptionDto
{
    public long Id { get; set; }
    public long GymId { get; set; }
    public string? GymName { get; set; }
    public long TraineeId { get; set; }
    public string? TraineeName { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public decimal? Price { get; set; }
    public int Status { get; set; }
    public string StatusName => Status switch
    {
        0 => "Pending",
        1 => "Active",
        2 => "Expired",
        3 => "Cancelled",
        _ => "Unknown"
    };
}

public class CreateSubscriptionRequest
{
    [Required] public long TraineeId { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public decimal Price { get; set; }
    public int Status { get; set; } = 1;
}

public class UpdateSubscriptionRequest
{
    [Required] public long TraineeId { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public decimal Price { get; set; }
    public int Status { get; set; } = 1;
}

public class SubscriptionListQuery
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? Search { get; set; }
    public int? Status { get; set; }
    public long? TraineeId { get; set; }
}

public class PaymentDto
{
    public long Id { get; set; }
    public long SubscriptionId { get; set; }
    public decimal Amount { get; set; }
    public int PaymentMethod { get; set; }
    public DateTime PaidAt { get; set; }
}

public class CreatePaymentRequest
{
    [Required] public long SubscriptionId { get; set; }
    public decimal Amount { get; set; }
    public int PaymentMethod { get; set; }
}
