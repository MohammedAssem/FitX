using FitX.Application.Common;

namespace FitX.Application.DTOs.Audit;

public class AuditLogDto
{
    public long Id { get; set; }
    public long? UserId { get; set; }
    public string? UserName { get; set; }
    public string? UserRole { get; set; }
    public long? GymId { get; set; }
    public string Action { get; set; } = default!;
    public string? EntityType { get; set; }
    public long? EntityId { get; set; }
    public string? Details { get; set; }
    public string? Ip { get; set; }
    public string? TraceId { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AuditLogQuery : PageQuery
{
    public long? UserId { get; set; }
    public long? GymId { get; set; }
    public string? Action { get; set; }       // exact-match
    public string? EntityType { get; set; }   // exact-match
    public long? EntityId { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
}
