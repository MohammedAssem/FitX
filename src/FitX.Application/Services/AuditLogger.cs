namespace FitX.Application.Services;

/// <summary>
/// Append-only audit logger. The implementation lives in <c>FitX.Infrastructure</c>
/// because it captures the current <c>HttpContext</c> (IP, user agent, trace id).
/// Callers in services should depend on this interface and forget about that detail.
/// </summary>
public interface IAuditLogger
{
    /// <summary>
    /// Record a single auditable action. Safe to call without awaiting from
    /// fire-and-forget contexts — the implementation swallows + logs storage
    /// failures so an audit-table outage never breaks the audited action.
    /// </summary>
    /// <param name="action">"&lt;EntityType&gt;.&lt;Verb&gt;" — e.g. "MealPlan.Delete", "User.RoleChange".</param>
    /// <param name="entityType">Logical entity name. Free-form but match your EF entity name for greppability.</param>
    /// <param name="entityId">PK of the affected row when applicable.</param>
    /// <param name="details">Anything JSON-serializable — diff, parameters, error context.</param>
    Task LogAsync(string action, string? entityType = null, long? entityId = null, object? details = null, CancellationToken ct = default);
}
