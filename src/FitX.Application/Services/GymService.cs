using FitX.Application.Common;
using FitX.Application.DTOs.Gym;
using FitX.Application.Interfaces;
using FitX.Domain.Entities;
using FitX.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace FitX.Application.Services;

public interface IGymService
{
    Task<PagedResult<GymDto>> GetAllAsync(PageQuery query, CancellationToken ct = default);
    Task<Result<GymDto>> GetByIdAsync(long id, CancellationToken ct = default);
    Task<Result<GymDto>> CreateAsync(CreateGymRequest request, CancellationToken ct = default);
    Task<Result<GymDto>> UpdateAsync(long id, UpdateGymRequest request, CancellationToken ct = default);
    Task<Result> DeleteAsync(long id, CancellationToken ct = default);
    Task<List<GymLookupDto>> GetLookupAsync(string? query, CancellationToken ct = default);
}

public class GymService : IGymService
{
    private readonly IApplicationDbContext _db;
    public GymService(IApplicationDbContext db) => _db = db;

    public async Task<PagedResult<GymDto>> GetAllAsync(PageQuery query, CancellationToken ct = default)
    {
        var q = _db.Gyms.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(query.Search))
            q = q.Where(g => g.Name.Contains(query.Search) || g.Slug.Contains(query.Search));

        var total = await q.CountAsync(ct);
        var items = await q
            .OrderBy(g => g.Name)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(g => new GymDto
            {
                Id = g.Id,
                Name = g.Name,
                Slug = g.Slug,
                PhoneNumber = g.PhoneNumber,
                Address = g.Address,
                LogoUrl = g.LogoUrl,
                IsActive = g.IsActive,
                CreatedAt = g.CreatedAt,
                CountUsers = g.CountUsers,
                StartDate = g.StartDate,
                EndDate = g.EndDate,
                TotalUsers = g.Users.Count,
                ActiveSubscriptions = g.Subscriptions.Count(s => s.Status == (int)SubscriptionStatusValue.Active)
            })
            .ToListAsync(ct);

        return PagedResult<GymDto>.Create(items, query.Page, query.PageSize, total);
    }

    public async Task<Result<GymDto>> GetByIdAsync(long id, CancellationToken ct = default)
    {
        var g = await _db.Gyms.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (g == null) return Result<GymDto>.Failure("Gym not found");
        return Result<GymDto>.Success(new GymDto
        {
            Id = g.Id, Name = g.Name, Slug = g.Slug, PhoneNumber = g.PhoneNumber,
            Address = g.Address, LogoUrl = g.LogoUrl, IsActive = g.IsActive,
            CreatedAt = g.CreatedAt, CountUsers = g.CountUsers, StartDate = g.StartDate, EndDate = g.EndDate
        });
    }

    public async Task<Result<GymDto>> CreateAsync(CreateGymRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return Result<GymDto>.Failure("Name is required");
        if (string.IsNullOrWhiteSpace(request.Slug))
            return Result<GymDto>.Failure("Slug is required");

        if (request.StartDate.HasValue && request.EndDate.HasValue && request.EndDate < request.StartDate)
            return Result<GymDto>.Failure("End date must be on or after start date");

        var slug = request.Slug.Trim().ToLowerInvariant();
        if (await _db.Gyms.AnyAsync(g => g.Slug == slug, ct))
            return Result<GymDto>.Failure("Slug already in use");

        var gym = new Gym
        {
            Name = request.Name.Trim(),
            Slug = slug,
            PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim(),
            Address = string.IsNullOrWhiteSpace(request.Address) ? null : request.Address.Trim(),
            LogoUrl = string.IsNullOrWhiteSpace(request.LogoUrl) ? null : request.LogoUrl.Trim(),
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            StartDate = request.StartDate,
            EndDate = request.EndDate
        };
        _db.Gyms.Add(gym);
        await _db.SaveChangesAsync(ct);

        return Result<GymDto>.Success(new GymDto
        {
            Id = gym.Id, Name = gym.Name, Slug = gym.Slug, PhoneNumber = gym.PhoneNumber,
            Address = gym.Address, LogoUrl = gym.LogoUrl, IsActive = gym.IsActive,
            CreatedAt = gym.CreatedAt, StartDate = gym.StartDate, EndDate = gym.EndDate
        });
    }

    public async Task<Result<GymDto>> UpdateAsync(long id, UpdateGymRequest request, CancellationToken ct = default)
    {
        var gym = await _db.Gyms.FirstOrDefaultAsync(g => g.Id == id, ct);
        if (gym == null) return Result<GymDto>.Failure("Gym not found");

        if (string.IsNullOrWhiteSpace(request.Name))
            return Result<GymDto>.Failure("Name is required");
        if (string.IsNullOrWhiteSpace(request.Slug))
            return Result<GymDto>.Failure("Slug is required");
        if (request.StartDate.HasValue && request.EndDate.HasValue && request.EndDate < request.StartDate)
            return Result<GymDto>.Failure("End date must be on or after start date");

        var newSlug = request.Slug.Trim().ToLowerInvariant();
        if (newSlug != gym.Slug && await _db.Gyms.AnyAsync(g => g.Slug == newSlug && g.Id != id, ct))
            return Result<GymDto>.Failure("Slug already in use");

        gym.Name = request.Name.Trim();
        gym.Slug = newSlug;
        gym.PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim();
        gym.Address = string.IsNullOrWhiteSpace(request.Address) ? null : request.Address.Trim();
        gym.LogoUrl = string.IsNullOrWhiteSpace(request.LogoUrl) ? null : request.LogoUrl.Trim();
        gym.IsActive = request.IsActive;
        gym.StartDate = request.StartDate;
        gym.EndDate = request.EndDate;

        await _db.SaveChangesAsync(ct);

        return Result<GymDto>.Success(new GymDto
        {
            Id = gym.Id, Name = gym.Name, Slug = gym.Slug, PhoneNumber = gym.PhoneNumber,
            Address = gym.Address, LogoUrl = gym.LogoUrl, IsActive = gym.IsActive,
            CreatedAt = gym.CreatedAt, CountUsers = gym.CountUsers,
            StartDate = gym.StartDate, EndDate = gym.EndDate
        });
    }

    public async Task<Result> DeleteAsync(long id, CancellationToken ct = default)
    {
        var gym = await _db.Gyms.FirstOrDefaultAsync(g => g.Id == id, ct);
        if (gym == null) return Result.Failure("Gym not found");

        // Refuse to delete if there are users / subscriptions / coaches / trainees still attached.
        var userCount = await _db.Users.CountAsync(u => u.GymId == id, ct);
        if (userCount > 0)
            return Result.Failure($"Cannot delete: {userCount} user(s) still belong to this gym. Deactivate it instead, or move users first.");

        var subCount = await _db.Subscriptions.CountAsync(s => s.GymId == id, ct);
        if (subCount > 0)
            return Result.Failure($"Cannot delete: {subCount} subscription(s) reference this gym.");

        _db.Gyms.Remove(gym);
        await _db.SaveChangesAsync(ct);
        return Result.Success();
    }

    public async Task<List<GymLookupDto>> GetLookupAsync(string? query, CancellationToken ct = default)
    {
        var q = _db.Gyms.AsNoTracking().Where(g => g.IsActive);
        if (!string.IsNullOrWhiteSpace(query))
        {
            var term = query.Trim();
            q = q.Where(g => g.Name.Contains(term) || g.Slug.Contains(term));
        }
        return await q
            .OrderBy(g => g.Name)
            .Take(50)
            .Select(g => new GymLookupDto
            {
                Id = g.Id,
                Name = g.Name,
                Slug = g.Slug,
                LogoUrl = g.LogoUrl
            })
            .ToListAsync(ct);
    }
}
