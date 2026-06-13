using FitX.Application.Common;
using FitX.Application.DTOs.Notification;
using FitX.Application.Interfaces;
using FitX.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FitX.Application.Services;

public interface INotificationService
{
    Task<NotificationListResponse> GetMineAsync(int take = 50, CancellationToken ct = default);
    Task<int> GetUnreadCountAsync(CancellationToken ct = default);
    Task<Result<NotificationDto>> MarkReadAsync(long id, bool value, CancellationToken ct = default);
    Task<Result> MarkAllReadAsync(CancellationToken ct = default);
    Task<Result<NotificationDto>> CreateAsync(CreateNotificationRequest request, CancellationToken ct = default);
}

public class NotificationService : INotificationService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _user;

    public NotificationService(IApplicationDbContext db, ICurrentUserService user)
    {
        _db = db;
        _user = user;
    }

    public async Task<NotificationListResponse> GetMineAsync(int take = 50, CancellationToken ct = default)
    {
        if (!_user.UserId.HasValue) return new();

        var items = await _db.Notifications.AsNoTracking()
            .Where(n => n.UserId == _user.UserId)
            .OrderByDescending(n => n.CreatedAt)
            .Take(take)
            .Select(n => new NotificationDto
            {
                Id = n.Id,
                UserId = n.UserId,
                Title = n.Title,
                Body = n.Body,
                IsRead = n.IsRead,
                CreatedAt = n.CreatedAt
            })
            .ToListAsync(ct);

        var unread = items.Count(n => !n.IsRead);
        return new NotificationListResponse { Items = items, UnreadCount = unread };
    }

    public async Task<int> GetUnreadCountAsync(CancellationToken ct = default)
    {
        if (!_user.UserId.HasValue) return 0;
        return await _db.Notifications
            .CountAsync(n => n.UserId == _user.UserId && !n.IsRead, ct);
    }

    public async Task<Result<NotificationDto>> MarkReadAsync(long id, bool value, CancellationToken ct = default)
    {
        if (!_user.UserId.HasValue) return Result<NotificationDto>.Failure("Auth required");
        var n = await _db.Notifications.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (n == null) return Result<NotificationDto>.Failure("Notification not found");
        if (n.UserId != _user.UserId) return Result<NotificationDto>.Failure("Access denied");

        n.IsRead = value;
        await _db.SaveChangesAsync(ct);
        return Result<NotificationDto>.Success(new NotificationDto
        {
            Id = n.Id, UserId = n.UserId, Title = n.Title, Body = n.Body,
            IsRead = n.IsRead, CreatedAt = n.CreatedAt
        });
    }

    public async Task<Result> MarkAllReadAsync(CancellationToken ct = default)
    {
        if (!_user.UserId.HasValue) return Result.Failure("Auth required");

        var unread = await _db.Notifications
            .Where(n => n.UserId == _user.UserId && !n.IsRead)
            .ToListAsync(ct);
        foreach (var n in unread) n.IsRead = true;
        await _db.SaveChangesAsync(ct);
        return Result.Success();
    }

    public async Task<Result<NotificationDto>> CreateAsync(CreateNotificationRequest request, CancellationToken ct = default)
    {
        var n = new Notification
        {
            UserId = request.UserId,
            Title = request.Title,
            Body = request.Body,
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        };
        _db.Notifications.Add(n);
        await _db.SaveChangesAsync(ct);
        return Result<NotificationDto>.Success(new NotificationDto
        {
            Id = n.Id, UserId = n.UserId, Title = n.Title, Body = n.Body,
            IsRead = n.IsRead, CreatedAt = n.CreatedAt
        });
    }
}
