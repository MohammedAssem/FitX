using FitX.Application.Common;
using FitX.Application.DTOs.Audit;
using FitX.Application.Interfaces;
using FitX.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace FitX.Application.Services;

public interface IAuditLogQueryService
{
    Task<PagedResult<AuditLogDto>> GetAllAsync(AuditLogQuery query, CancellationToken ct = default);
}

public class AuditLogQueryService : IAuditLogQueryService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _user;

    public AuditLogQueryService(IApplicationDbContext db, ICurrentUserService user)
    {
        _db = db; _user = user;
    }

    public async Task<PagedResult<AuditLogDto>> GetAllAsync(AuditLogQuery query, CancellationToken ct = default)
    {
        var q = _db.AuditLogs.AsNoTracking().AsQueryable();

        // Scope: SuperAdmin sees everything; Admin sees their gym only; others not permitted (controller enforces).
        if (_user.Role != UserRole.SuperAdmin && _user.GymId.HasValue)
            q = q.Where(a => a.GymId == _user.GymId);

        if (query.UserId.HasValue) q = q.Where(a => a.UserId == query.UserId);
        if (query.GymId.HasValue) q = q.Where(a => a.GymId == query.GymId);
        if (!string.IsNullOrWhiteSpace(query.Action)) q = q.Where(a => a.Action == query.Action);
        if (!string.IsNullOrWhiteSpace(query.EntityType)) q = q.Where(a => a.EntityType == query.EntityType);
        if (query.EntityId.HasValue) q = q.Where(a => a.EntityId == query.EntityId);
        if (query.From.HasValue) q = q.Where(a => a.CreatedAt >= query.From);
        if (query.To.HasValue)   q = q.Where(a => a.CreatedAt <= query.To);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var s = query.Search.Trim();
            q = q.Where(a =>
                a.Action.Contains(s) ||
                (a.UserName != null && a.UserName.Contains(s)) ||
                (a.EntityType != null && a.EntityType.Contains(s)));
        }

        var total = await q.CountAsync(ct);
        var items = await q
            .OrderByDescending(a => a.CreatedAt)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(Math.Min(query.PageSize, 200))
            .Select(a => new AuditLogDto
            {
                Id = a.Id,
                UserId = a.UserId,
                UserName = a.UserName,
                UserRole = a.UserRole,
                GymId = a.GymId,
                Action = a.Action,
                EntityType = a.EntityType,
                EntityId = a.EntityId,
                Details = a.Details,
                Ip = a.Ip,
                TraceId = a.TraceId,
                CreatedAt = a.CreatedAt
            })
            .ToListAsync(ct);

        return PagedResult<AuditLogDto>.Create(items, query.Page, query.PageSize, total);
    }
}
