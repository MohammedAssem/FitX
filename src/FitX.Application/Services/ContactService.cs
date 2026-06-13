using FitX.Application.Common;
using FitX.Application.DTOs.Contact;
using FitX.Application.Interfaces;
using FitX.Domain.Entities;
using FitX.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace FitX.Application.Services;

public interface IContactService
{
    Task<Result<ContactUsDto>> CreateAsync(CreateContactUsRequest request, CancellationToken ct = default);
    Task<PagedResult<ContactUsDto>> GetAllAsync(ContactUsQuery query, CancellationToken ct = default);
    Task<Result<ContactUsDto>> MarkReadAsync(long id, bool isRead, CancellationToken ct = default);
    Task<Result<ContactUsDto>> MarkHandledAsync(long id, bool isHandled, CancellationToken ct = default);
    Task<Result> DeleteAsync(long id, CancellationToken ct = default);
}

public class ContactService : IContactService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _current;

    public ContactService(IApplicationDbContext db, ICurrentUserService current)
    {
        _db = db;
        _current = current;
    }

    public async Task<Result<ContactUsDto>> CreateAsync(CreateContactUsRequest request, CancellationToken ct = default)
    {
        // If GymId is supplied (e.g., logged-in user), denormalize the gym name onto the row.
        string? gymName = null;
        if (request.GymId.HasValue)
        {
            gymName = await _db.Gyms.AsNoTracking()
                .Where(g => g.Id == request.GymId)
                .Select(g => g.Name)
                .FirstOrDefaultAsync(ct);
        }

        var entity = new ContactUs
        {
            GymId = request.GymId,
            GymName = gymName,
            FullName = request.FullName.Trim(),
            Email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim(),
            PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim(),
            Subject = string.IsNullOrWhiteSpace(request.Subject) ? null : request.Subject.Trim(),
            Message = request.Message.Trim(),
            CreatedAt = DateTime.UtcNow,
            IsRead = false,
            IsHandled = false
        };
        _db.ContactUs.Add(entity);
        await _db.SaveChangesAsync(ct);
        return Result<ContactUsDto>.Success(MapDto(entity));
    }

    public async Task<PagedResult<ContactUsDto>> GetAllAsync(ContactUsQuery query, CancellationToken ct = default)
    {
        var q = _db.ContactUs.AsNoTracking().AsQueryable();

        // SuperAdmin sees all gyms (and untargeted/null-gym messages).
        // Admin sees only messages targeted at their gym OR untargeted public messages.
        if (_current.Role == UserRole.SuperAdmin)
        {
            if (query.GymId.HasValue) q = q.Where(c => c.GymId == query.GymId);
        }
        else if (_current.Role == UserRole.Admin && _current.GymId.HasValue)
        {
            q = q.Where(c => c.GymId == _current.GymId || c.GymId == null);
        }
        else
        {
            return PagedResult<ContactUsDto>.Create(Array.Empty<ContactUsDto>(), query.Page, query.PageSize, 0);
        }

        if (!string.IsNullOrWhiteSpace(query.Email))
        {
            var em = query.Email.Trim();
            q = q.Where(c => c.Email != null && c.Email.Contains(em));
        }
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var s = query.Search.Trim();
            q = q.Where(c =>
                c.FullName.Contains(s) ||
                (c.Email != null && c.Email.Contains(s)) ||
                (c.PhoneNumber != null && c.PhoneNumber.Contains(s)) ||
                c.Message.Contains(s) ||
                (c.Subject != null && c.Subject.Contains(s)));
        }
        if (query.IsRead.HasValue) q = q.Where(c => c.IsRead == query.IsRead.Value);
        if (query.IsHandled.HasValue) q = q.Where(c => c.IsHandled == query.IsHandled.Value);

        var total = await q.CountAsync(ct);

        var items = await q
            .OrderByDescending(c => c.CreatedAt)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(c => new ContactUsDto
            {
                Id = c.Id,
                GymId = c.GymId,
                GymName = c.GymName,
                FullName = c.FullName,
                Email = c.Email,
                PhoneNumber = c.PhoneNumber,
                Subject = c.Subject,
                Message = c.Message,
                IsRead = c.IsRead,
                IsHandled = c.IsHandled,
                CreatedAt = c.CreatedAt,
                HandledAt = c.HandledAt,
                HandledByName = c.HandledByName
            })
            .ToListAsync(ct);

        return PagedResult<ContactUsDto>.Create(items, query.Page, query.PageSize, total);
    }

    public async Task<Result<ContactUsDto>> MarkReadAsync(long id, bool isRead, CancellationToken ct = default)
    {
        var entity = await _db.ContactUs.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (entity == null) return Result<ContactUsDto>.Failure("Message not found");
        if (!CanAccess(entity)) return Result<ContactUsDto>.Failure("Access denied");
        entity.IsRead = isRead;
        await _db.SaveChangesAsync(ct);
        return Result<ContactUsDto>.Success(MapDto(entity));
    }

    public async Task<Result<ContactUsDto>> MarkHandledAsync(long id, bool isHandled, CancellationToken ct = default)
    {
        var entity = await _db.ContactUs.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (entity == null) return Result<ContactUsDto>.Failure("Message not found");
        if (!CanAccess(entity)) return Result<ContactUsDto>.Failure("Access denied");

        entity.IsHandled = isHandled;
        entity.HandledAt = isHandled ? DateTime.UtcNow : null;
        entity.HandledByName = isHandled ? await ResolveCurrentUserNameAsync(ct) : null;
        if (isHandled) entity.IsRead = true;
        await _db.SaveChangesAsync(ct);
        return Result<ContactUsDto>.Success(MapDto(entity));
    }

    public async Task<Result> DeleteAsync(long id, CancellationToken ct = default)
    {
        var entity = await _db.ContactUs.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (entity == null) return Result.Failure("Message not found");
        if (!CanAccess(entity)) return Result.Failure("Access denied");

        _db.ContactUs.Remove(entity);
        await _db.SaveChangesAsync(ct);
        return Result.Success();
    }

    private bool CanAccess(ContactUs c)
    {
        if (_current.Role == UserRole.SuperAdmin) return true;
        if (_current.Role == UserRole.Admin)
            return c.GymId == _current.GymId || c.GymId == null;
        return false;
    }

    private async Task<string?> ResolveCurrentUserNameAsync(CancellationToken ct)
    {
        if (!_current.UserId.HasValue) return null;
        return await _db.Users
            .Where(u => u.Id == _current.UserId)
            .Select(u => u.FullName)
            .FirstOrDefaultAsync(ct);
    }

    private static ContactUsDto MapDto(ContactUs c) => new()
    {
        Id = c.Id,
        GymId = c.GymId,
        GymName = c.GymName,
        FullName = c.FullName,
        Email = c.Email,
        PhoneNumber = c.PhoneNumber,
        Subject = c.Subject,
        Message = c.Message,
        IsRead = c.IsRead,
        IsHandled = c.IsHandled,
        CreatedAt = c.CreatedAt,
        HandledAt = c.HandledAt,
        HandledByName = c.HandledByName
    };
}
