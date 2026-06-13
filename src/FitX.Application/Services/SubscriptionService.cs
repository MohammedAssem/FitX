using FitX.Application.Common;
using FitX.Application.DTOs.Subscription;
using FitX.Application.Interfaces;
using FitX.Domain.Entities;
using FitX.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace FitX.Application.Services;

public interface ISubscriptionService
{
    Task<PagedResult<SubscriptionDto>> GetAllAsync(SubscriptionListQuery query, CancellationToken ct = default);
    Task<Result<SubscriptionDto>> GetByIdAsync(long id, CancellationToken ct = default);
    Task<Result<SubscriptionDto>> CreateAsync(CreateSubscriptionRequest request, CancellationToken ct = default);
    Task<Result<SubscriptionDto>> UpdateAsync(long id, UpdateSubscriptionRequest request, CancellationToken ct = default);
    Task<Result> DeleteAsync(long id, CancellationToken ct = default);
    Task<Result<PaymentDto>> RecordPaymentAsync(CreatePaymentRequest request, CancellationToken ct = default);
}

public class SubscriptionService : ISubscriptionService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _user;

    public SubscriptionService(IApplicationDbContext db, ICurrentUserService user)
    {
        _db = db;
        _user = user;
    }

    public async Task<PagedResult<SubscriptionDto>> GetAllAsync(SubscriptionListQuery query, CancellationToken ct = default)
    {
        var q = _db.Subscriptions.AsNoTracking().AsQueryable();

        // SuperAdmin sees everything; everyone else is scoped to their gym.
        if (_user.Role != UserRole.SuperAdmin && _user.GymId.HasValue)
            q = q.Where(s => s.GymId == _user.GymId);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            q = q.Where(s =>
                (s.Trainee.User != null && s.Trainee.User.FullName.Contains(term)) ||
                (s.Trainee.User != null && s.Trainee.User.PhoneNumber.Contains(term)) ||
                (s.Trainee.User != null && s.Trainee.User.Email != null && s.Trainee.User.Email.Contains(term)));
        }
        if (query.Status.HasValue) q = q.Where(s => s.Status == query.Status);
        if (query.TraineeId.HasValue) q = q.Where(s => s.TraineeId == query.TraineeId);

        var total = await q.CountAsync(ct);

        var items = await q
            .Include(s => s.Gym)
            .Include(s => s.Trainee).ThenInclude(t => t.User)
            .OrderByDescending(s => s.EndDate)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(s => new SubscriptionDto
            {
                Id = s.Id,
                GymId = s.GymId,
                GymName = s.Gym != null ? s.Gym.Name : null,
                TraineeId = s.TraineeId,
                TraineeName = s.Trainee.User != null ? s.Trainee.User.FullName : null,
                StartDate = s.StartDate,
                EndDate = s.EndDate,
                Price = s.Price,
                Status = s.Status
            })
            .ToListAsync(ct);

        return PagedResult<SubscriptionDto>.Create(items, query.Page, query.PageSize, total);
    }

    public async Task<Result<SubscriptionDto>> GetByIdAsync(long id, CancellationToken ct = default)
    {
        var s = await LoadAsync(id, ct);
        if (s == null) return Result<SubscriptionDto>.Failure("Subscription not found");
        if (!CanAccess(s)) return Result<SubscriptionDto>.Failure("Access denied");
        return Result<SubscriptionDto>.Success(MapDto(s));
    }

    public async Task<Result<SubscriptionDto>> CreateAsync(CreateSubscriptionRequest request, CancellationToken ct = default)
    {
        if (!_user.GymId.HasValue) return Result<SubscriptionDto>.Failure("Gym context required");
        if (request.EndDate < request.StartDate)
            return Result<SubscriptionDto>.Failure("End date must be on or after start date");
        if (request.Price < 0)
            return Result<SubscriptionDto>.Failure("Price cannot be negative");

        // GymId always comes from the authenticated user's token — never from the request.
        var gymId = _user.GymId.Value;

        // Trainee must belong to the same gym (unless SuperAdmin).
        var trainee = await _db.Trainees.FirstOrDefaultAsync(t => t.Id == request.TraineeId, ct);
        if (trainee == null) return Result<SubscriptionDto>.Failure("Trainee not found");
        if (_user.Role != UserRole.SuperAdmin && trainee.GymId != gymId)
            return Result<SubscriptionDto>.Failure("Trainee does not belong to your gym");

        var sub = new Subscription
        {
            GymId = _user.Role == UserRole.SuperAdmin ? trainee.GymId : gymId,
            TraineeId = request.TraineeId,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            Price = request.Price,
            Status = request.Status
        };
        _db.Subscriptions.Add(sub);
        await _db.SaveChangesAsync(ct);

        var loaded = await LoadAsync(sub.Id, ct);
        return Result<SubscriptionDto>.Success(MapDto(loaded!));
    }

    public async Task<Result<SubscriptionDto>> UpdateAsync(long id, UpdateSubscriptionRequest request, CancellationToken ct = default)
    {
        var sub = await _db.Subscriptions.FirstOrDefaultAsync(s => s.Id == id, ct);
        if (sub == null) return Result<SubscriptionDto>.Failure("Subscription not found");
        if (!CanAccess(sub)) return Result<SubscriptionDto>.Failure("Access denied");

        if (request.EndDate < request.StartDate)
            return Result<SubscriptionDto>.Failure("End date must be on or after start date");
        if (request.Price < 0)
            return Result<SubscriptionDto>.Failure("Price cannot be negative");

        // The TraineeId can be reassigned within the same gym (or any gym for SuperAdmin).
        if (request.TraineeId != sub.TraineeId)
        {
            var newTrainee = await _db.Trainees.FirstOrDefaultAsync(t => t.Id == request.TraineeId, ct);
            if (newTrainee == null) return Result<SubscriptionDto>.Failure("Trainee not found");
            if (_user.Role != UserRole.SuperAdmin && newTrainee.GymId != sub.GymId)
                return Result<SubscriptionDto>.Failure("Trainee does not belong to this gym");
            sub.TraineeId = request.TraineeId;
        }

        sub.StartDate = request.StartDate;
        sub.EndDate = request.EndDate;
        sub.Price = request.Price;
        sub.Status = request.Status;

        await _db.SaveChangesAsync(ct);

        var loaded = await LoadAsync(sub.Id, ct);
        return Result<SubscriptionDto>.Success(MapDto(loaded!));
    }

    public async Task<Result> DeleteAsync(long id, CancellationToken ct = default)
    {
        var sub = await _db.Subscriptions.FirstOrDefaultAsync(s => s.Id == id, ct);
        if (sub == null) return Result.Failure("Subscription not found");
        if (!CanAccess(sub)) return Result.Failure("Access denied");

        var hasPayments = await _db.Payments.AnyAsync(p => p.SubscriptionId == id, ct);
        if (hasPayments)
            return Result.Failure("Cannot delete: this subscription has recorded payments. Cancel it instead (set Status to Cancelled).");

        _db.Subscriptions.Remove(sub);
        await _db.SaveChangesAsync(ct);
        return Result.Success();
    }

    public async Task<Result<PaymentDto>> RecordPaymentAsync(CreatePaymentRequest request, CancellationToken ct = default)
    {
        var sub = await _db.Subscriptions.FirstOrDefaultAsync(s => s.Id == request.SubscriptionId, ct);
        if (sub == null) return Result<PaymentDto>.Failure("Subscription not found");
        if (!CanAccess(sub)) return Result<PaymentDto>.Failure("Access denied");

        var payment = new Payment
        {
            SubscriptionId = sub.Id,
            Amount = request.Amount,
            PaymentMethod = request.PaymentMethod,
            PaidAt = DateTime.UtcNow
        };
        _db.Payments.Add(payment);
        await _db.SaveChangesAsync(ct);

        return Result<PaymentDto>.Success(new PaymentDto
        {
            Id = payment.Id, SubscriptionId = payment.SubscriptionId,
            Amount = payment.Amount, PaymentMethod = payment.PaymentMethod, PaidAt = payment.PaidAt
        });
    }

    private async Task<Subscription?> LoadAsync(long id, CancellationToken ct) =>
        await _db.Subscriptions
            .Include(s => s.Gym)
            .Include(s => s.Trainee).ThenInclude(t => t.User)
            .FirstOrDefaultAsync(s => s.Id == id, ct);

    private bool CanAccess(Subscription s)
    {
        if (_user.Role == UserRole.SuperAdmin) return true;
        return _user.GymId == s.GymId;
    }

    private static SubscriptionDto MapDto(Subscription s) => new()
    {
        Id = s.Id,
        GymId = s.GymId,
        GymName = s.Gym?.Name,
        TraineeId = s.TraineeId,
        TraineeName = s.Trainee?.User?.FullName,
        StartDate = s.StartDate,
        EndDate = s.EndDate,
        Price = s.Price,
        Status = s.Status
    };
}
