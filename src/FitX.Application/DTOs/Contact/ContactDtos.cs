using System.ComponentModel.DataAnnotations;

namespace FitX.Application.DTOs.Contact;

public class CreateContactUsRequest
{
    [Required, MaxLength(150)] public string FullName { get; set; } = default!;
    [EmailAddress, MaxLength(150)] public string? Email { get; set; }
    [MaxLength(40)] public string? PhoneNumber { get; set; }
    [MaxLength(200)] public string? Subject { get; set; }
    [Required, MinLength(5), MaxLength(4000)] public string Message { get; set; } = default!;
    public long? GymId { get; set; }
}

public class ContactUsDto
{
    public long Id { get; set; }
    public long? GymId { get; set; }
    public string? GymName { get; set; }
    public string FullName { get; set; } = default!;
    public string? Email { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Subject { get; set; }
    public string Message { get; set; } = default!;
    public bool IsRead { get; set; }
    public bool IsHandled { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? HandledAt { get; set; }
    public string? HandledByName { get; set; }
}

public class ContactUsQuery
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? Search { get; set; }
    public string? Email { get; set; }
    public bool? IsRead { get; set; }
    public bool? IsHandled { get; set; }
    public long? GymId { get; set; }
}
