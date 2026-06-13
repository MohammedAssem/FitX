using System.Text.Json;
using FitX.Application.Interfaces;
using FitX.Application.Services;
using FitX.Domain.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace FitX.Infrastructure.Services;

/// <summary>
/// EF Core + HttpContext-backed implementation of <see cref="IAuditLogger"/>.
/// Storage failures are swallowed and logged so they can never break the
/// caller — audit is a side effect, not a control-flow signal.
/// </summary>
public class AuditLogger : IAuditLogger
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _user;
    private readonly IHttpContextAccessor _http;
    private readonly ILogger<AuditLogger> _log;

    public AuditLogger(IApplicationDbContext db,
        ICurrentUserService user,
        IHttpContextAccessor http,
        ILogger<AuditLogger> log)
    {
        _db = db; _user = user; _http = http; _log = log;
    }

    public async Task LogAsync(string action, string? entityType = null, long? entityId = null, object? details = null, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(action)) return;

        try
        {
            var ctx = _http.HttpContext;
            var entry = new AuditLog
            {
                UserId = _user.UserId,
                UserName = ctx?.User?.Identity?.Name,
                UserRole = _user.Role,
                GymId = _user.GymId,
                Action = action,
                EntityType = entityType,
                EntityId = entityId,
                Details = details == null ? null : JsonSerializer.Serialize(details),
                Ip = ctx?.Connection?.RemoteIpAddress?.ToString(),
                UserAgent = ctx?.Request?.Headers.UserAgent.ToString(),
                TraceId = ctx?.TraceIdentifier,
                CreatedAt = DateTime.UtcNow
            };

            _db.AuditLogs.Add(entry);
            await _db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            _log.LogWarning(ex, "Failed to persist audit log for action {Action}", action);
        }
    }
}
