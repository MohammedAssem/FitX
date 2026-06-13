namespace FitX.Domain.Entities;

/// <summary>
/// Append-only record of "user X did Y on entity Z at time T". Snapshots the
/// actor's name, role and gym at the moment of the action so a later rename or
/// gym transfer doesn't rewrite history.
/// </summary>
public partial class AuditLog
{
    public long Id { get; set; }

    public long? UserId { get; set; }
    public string? UserName { get; set; }
    public string? UserRole { get; set; }
    public long? GymId { get; set; }

    public string Action { get; set; } = null!;        // "MealPlan.Delete", "User.RoleChange", ...
    public string? EntityType { get; set; }            // "MealPlan", "User", ...
    public long? EntityId { get; set; }

    /// <summary>Free-form JSON payload — diffs, parameters, error context.</summary>
    public string? Details { get; set; }

    public string? Ip { get; set; }
    public string? UserAgent { get; set; }
    public string? TraceId { get; set; }

    public DateTime CreatedAt { get; set; }
}
