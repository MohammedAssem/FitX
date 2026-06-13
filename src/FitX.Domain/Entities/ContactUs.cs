using System;

namespace FitX.Domain.Entities;

/// <summary>
/// Mapped to dbo.ContactUs.
/// GymName / HandledByName are denormalized columns kept on the row at write time
/// so we don't have to join to Gyms/Users when listing the inbox.
/// </summary>
public partial class ContactUs
{
    public long Id { get; set; }
    public long? GymId { get; set; }
    public string? GymName { get; set; }
    public string FullName { get; set; } = null!;
    public string? Email { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Subject { get; set; }
    public string Message { get; set; } = null!;
    public bool IsRead { get; set; }
    public bool IsHandled { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? HandledAt { get; set; }
    public string? HandledByName { get; set; }
}
