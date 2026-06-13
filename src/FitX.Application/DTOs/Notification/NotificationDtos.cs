using System.ComponentModel.DataAnnotations;

namespace FitX.Application.DTOs.Notification;

public class NotificationDto
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public string? Title { get; set; }
    public string? Body { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreateNotificationRequest
{
    [Required] public long UserId { get; set; }
    [Required, MaxLength(150)] public string Title { get; set; } = default!;
    [MaxLength(2000)] public string? Body { get; set; }
}

public class NotificationListResponse
{
    public List<NotificationDto> Items { get; set; } = new();
    public int UnreadCount { get; set; }
}
