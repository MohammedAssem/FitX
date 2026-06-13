using FitX.Application.Common;
using FitX.Application.DTOs.Nutrition;
using FitX.Application.Interfaces;
using FitX.Application.Realtime;
using FitX.Domain.Entities;
using FitX.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace FitX.Application.Services;

public interface IMealPlanService
{
    Task<PagedResult<MealPlanListItemDto>> GetAllAsync(MealPlanQuery query, CancellationToken ct = default);
    Task<Result<MealPlanDto>> GetByIdAsync(long id, CancellationToken ct = default);
    /// <summary>Current trainee's active plan (or null).</summary>
    Task<Result<MealPlanDto?>> GetMyActiveAsync(CancellationToken ct = default);
    Task<Result> SetActiveAsync(long id, CancellationToken ct = default);
    Task<Result> DeleteAsync(long id, CancellationToken ct = default);

    // Daily tracking
    Task<Result<DailyTrackingDto?>> GetTrackingForDateAsync(DateOnly date, CancellationToken ct = default);
    Task<Result<List<DailyTrackingDto>>> GetTrackingHistoryAsync(int days, CancellationToken ct = default);
    Task<Result<DailyTrackingDto>> UpsertTrackingAsync(UpsertDailyTrackingRequest request, CancellationToken ct = default);
    Task<Result> DeleteTrackingAsync(long id, CancellationToken ct = default);
}

public class MealPlanService : IMealPlanService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _user;
    private readonly IAuditLogger _audit;
    private readonly INotificationPublisher _publisher;

    public MealPlanService(
        IApplicationDbContext db,
        ICurrentUserService user,
        IAuditLogger audit,
        INotificationPublisher publisher)
    {
        _db = db; _user = user; _audit = audit; _publisher = publisher;
    }

    // ============================================================
    // MEAL PLANS
    // ============================================================

    public async Task<PagedResult<MealPlanListItemDto>> GetAllAsync(MealPlanQuery query, CancellationToken ct = default)
    {
        var q = _db.MealPlans.AsNoTracking()
            .Include(p => p.User).ThenInclude(u => u.Gym)
            .AsQueryable();

        // Scope: Trainee → own only; Coach/Admin → their gym; SuperAdmin → all.
        if (_user.Role == UserRole.Trainee && _user.UserId.HasValue)
            q = q.Where(p => p.UserId == _user.UserId);
        else if (_user.Role != UserRole.SuperAdmin && _user.GymId.HasValue)
            q = q.Where(p => p.GymId == _user.GymId);

        if (query.UserId.HasValue) q = q.Where(p => p.UserId == query.UserId);
        if (query.GymId.HasValue) q = q.Where(p => p.GymId == query.GymId);
        if (!string.IsNullOrWhiteSpace(query.Goal)) q = q.Where(p => p.Goal == query.Goal);
        if (query.IsActive.HasValue) q = q.Where(p => p.IsActive == query.IsActive);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var s = query.Search.Trim();
            q = q.Where(p =>
                p.PlanName.Contains(s) ||
                p.Goal.Contains(s) ||
                p.User.FullName.Contains(s));
        }

        var total = await q.CountAsync(ct);
        var items = await q
            .OrderByDescending(p => p.IsActive).ThenByDescending(p => p.CreatedAt)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(p => new MealPlanListItemDto
            {
                Id = p.Id,
                UserId = p.UserId,
                UserFullName = p.User.FullName,
                GymId = p.GymId,
                GymName = p.User.Gym != null ? p.User.Gym.Name : null,
                PlanName = p.PlanName,
                Goal = p.Goal,
                DailyCalories = p.DailyCalories,
                IsAiGenerated = p.IsAiGenerated,
                IsActive = p.IsActive,
                MealCount = p.Meals.Count,
                CreatedAt = p.CreatedAt
            })
            .ToListAsync(ct);

        return PagedResult<MealPlanListItemDto>.Create(items, query.Page, query.PageSize, total);
    }

    public async Task<Result<MealPlanDto>> GetByIdAsync(long id, CancellationToken ct = default)
    {
        var plan = await LoadFullAsync(id, ct);
        if (plan == null) return Result<MealPlanDto>.Failure("Meal plan not found");
        if (!CanRead(plan)) return Result<MealPlanDto>.Failure("Access denied");
        return Result<MealPlanDto>.Success(MapPlan(plan));
    }

    public async Task<Result<MealPlanDto?>> GetMyActiveAsync(CancellationToken ct = default)
    {
        if (!_user.UserId.HasValue) return Result<MealPlanDto?>.Failure("Not signed in");

        var plan = await _db.MealPlans.AsNoTracking()
            .Include(p => p.User).ThenInclude(u => u.Gym)
            .Include(p => p.Meals).ThenInclude(m => m.Items)
            .Where(p => p.UserId == _user.UserId && p.IsActive)
            .OrderByDescending(p => p.CreatedAt)
            .FirstOrDefaultAsync(ct);
        return Result<MealPlanDto?>.Success(plan == null ? null : MapPlan(plan));
    }

    public async Task<Result> SetActiveAsync(long id, CancellationToken ct = default)
    {
        var plan = await _db.MealPlans.Include(p => p.User).FirstOrDefaultAsync(p => p.Id == id, ct);
        if (plan == null) return Result.Failure("Meal plan not found");
        if (!CanWrite(plan)) return Result.Failure("Access denied");

        var siblings = await _db.MealPlans.Where(p => p.UserId == plan.UserId && p.IsActive).ToListAsync(ct);
        foreach (var s in siblings) { s.IsActive = false; s.UpdatedAt = DateTime.UtcNow; }
        plan.IsActive = true;
        plan.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        // Live ping — the trainee's open Diet page will refetch.
        await _publisher.PlanUpdatedAsync("MealPlan", plan.UserId, plan.Id, "Your meal plan changed.", ct);

        return Result.Success();
    }

    public async Task<Result> DeleteAsync(long id, CancellationToken ct = default)
    {
        var plan = await _db.MealPlans
            .Include(p => p.User)
            .Include(p => p.Meals).ThenInclude(m => m.Items)
            .FirstOrDefaultAsync(p => p.Id == id, ct);
        if (plan == null) return Result.Failure("Meal plan not found");
        if (!CanWrite(plan)) return Result.Failure("Access denied");

        // Detach daily tracking rows that point at this plan (set FK null).
        var tracking = await _db.DailyNutritionTracking.Where(t => t.MealPlanId == id).ToListAsync(ct);
        foreach (var t in tracking) t.MealPlanId = null;

        // Cascade meals + items manually (FKs are NO_ACTION).
        foreach (var meal in plan.Meals)
            _db.MealItems.RemoveRange(meal.Items);
        _db.Meals.RemoveRange(plan.Meals);
        _db.MealPlans.Remove(plan);

        await _db.SaveChangesAsync(ct);

        await _audit.LogAsync("MealPlan.Delete", "MealPlan", id, new
        {
            plan.PlanName, plan.Goal, plan.UserId, plan.GymId, MealCount = plan.Meals.Count
        }, ct);

        return Result.Success();
    }

    // ============================================================
    // DAILY TRACKING
    // ============================================================

    public async Task<Result<DailyTrackingDto?>> GetTrackingForDateAsync(DateOnly date, CancellationToken ct = default)
    {
        if (!_user.UserId.HasValue) return Result<DailyTrackingDto?>.Failure("Not signed in");
        var row = await _db.DailyNutritionTracking.AsNoTracking()
            .FirstOrDefaultAsync(t => t.UserId == _user.UserId && t.TrackingDate == date, ct);
        return Result<DailyTrackingDto?>.Success(row == null ? null : MapTracking(row));
    }

    public async Task<Result<List<DailyTrackingDto>>> GetTrackingHistoryAsync(int days, CancellationToken ct = default)
    {
        if (!_user.UserId.HasValue) return Result<List<DailyTrackingDto>>.Failure("Not signed in");
        days = Math.Clamp(days, 1, 90);
        var from = DateOnly.FromDateTime(DateTime.UtcNow.Date.AddDays(-days + 1));
        var rows = await _db.DailyNutritionTracking.AsNoTracking()
            .Where(t => t.UserId == _user.UserId && t.TrackingDate >= from)
            .OrderByDescending(t => t.TrackingDate)
            .Select(t => MapTracking(t))
            .ToListAsync(ct);
        return Result<List<DailyTrackingDto>>.Success(rows);
    }

    public async Task<Result<DailyTrackingDto>> UpsertTrackingAsync(UpsertDailyTrackingRequest request, CancellationToken ct = default)
    {
        if (!_user.UserId.HasValue) return Result<DailyTrackingDto>.Failure("Not signed in");

        var date = request.TrackingDate ?? DateOnly.FromDateTime(DateTime.UtcNow.Date);
        var row = await _db.DailyNutritionTracking
            .FirstOrDefaultAsync(t => t.UserId == _user.UserId && t.TrackingDate == date, ct);

        if (row == null)
        {
            row = new DailyNutritionTracking
            {
                UserId = _user.UserId.Value,
                TrackingDate = date,
                CreatedAt = DateTime.UtcNow
            };
            _db.DailyNutritionTracking.Add(row);
        }

        // Resolve MealPlanId: caller-supplied or fall back to the user's active plan.
        if (request.MealPlanId.HasValue)
        {
            row.MealPlanId = request.MealPlanId;
        }
        else if (row.MealPlanId == null)
        {
            var activeId = await _db.MealPlans
                .Where(p => p.UserId == _user.UserId && p.IsActive)
                .Select(p => (long?)p.Id)
                .FirstOrDefaultAsync(ct);
            row.MealPlanId = activeId;
        }

        row.TotalCalories = request.TotalCalories;
        row.TotalProtein = request.TotalProtein;
        row.TotalCarbs = request.TotalCarbs;
        row.TotalFat = request.TotalFat;
        row.WaterIntakeLiters = request.WaterIntakeLiters;
        row.Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();

        await _db.SaveChangesAsync(ct);
        return Result<DailyTrackingDto>.Success(MapTracking(row));
    }

    public async Task<Result> DeleteTrackingAsync(long id, CancellationToken ct = default)
    {
        if (!_user.UserId.HasValue) return Result.Failure("Not signed in");
        var row = await _db.DailyNutritionTracking.FirstOrDefaultAsync(t => t.Id == id, ct);
        if (row == null) return Result.Failure("Tracking row not found");
        if (row.UserId != _user.UserId && _user.Role != UserRole.SuperAdmin)
            return Result.Failure("Access denied");
        _db.DailyNutritionTracking.Remove(row);
        await _db.SaveChangesAsync(ct);
        return Result.Success();
    }

    // ---------- helpers ----------

    private async Task<MealPlan?> LoadFullAsync(long id, CancellationToken ct) =>
        await _db.MealPlans.AsNoTracking()
            .Include(p => p.User).ThenInclude(u => u.Gym)
            .Include(p => p.Meals).ThenInclude(m => m.Items)
            .FirstOrDefaultAsync(p => p.Id == id, ct);

    private bool CanRead(MealPlan plan)
    {
        if (_user.Role == UserRole.SuperAdmin) return true;
        if (_user.Role == UserRole.Trainee) return _user.UserId == plan.UserId;
        return _user.GymId.HasValue && plan.GymId == _user.GymId;     // Admin / Coach
    }

    private bool CanWrite(MealPlan plan) => CanRead(plan);

    private static MealPlanDto MapPlan(MealPlan p) => new()
    {
        Id = p.Id,
        UserId = p.UserId,
        UserFullName = p.User?.FullName,
        GymId = p.GymId,
        GymName = p.User?.Gym?.Name,
        AssessmentId = p.AssessmentId,
        PlanName = p.PlanName,
        Goal = p.Goal,
        DailyCalories = p.DailyCalories,
        ProteinGrams = p.ProteinGrams,
        CarbsGrams = p.CarbsGrams,
        FatGrams = p.FatGrams,
        WaterLiters = p.WaterLiters,
        Notes = p.Notes,
        IsAiGenerated = p.IsAiGenerated,
        IsActive = p.IsActive,
        StartDate = p.StartDate,
        EndDate = p.EndDate,
        CreatedAt = p.CreatedAt,
        UpdatedAt = p.UpdatedAt,
        Meals = p.Meals.OrderBy(m => m.SortOrder).Select(m => new MealDto
        {
            Id = m.Id, MealType = m.MealType, MealName = m.MealName,
            Description = m.Description, Calories = m.Calories,
            Protein = m.Protein, Carbs = m.Carbs, Fat = m.Fat,
            MealTime = m.MealTime, ImageUrl = m.ImageUrl,
            IsRecommended = m.IsRecommended, SortOrder = m.SortOrder,
            Items = m.Items.Select(i => new MealItemDto
            {
                Id = i.Id, FoodName = i.FoodName, Quantity = i.Quantity, Unit = i.Unit,
                Calories = i.Calories, Protein = i.Protein, Carbs = i.Carbs, Fat = i.Fat
            }).ToList()
        }).ToList()
    };

    private static DailyTrackingDto MapTracking(DailyNutritionTracking t) => new()
    {
        Id = t.Id, UserId = t.UserId, MealPlanId = t.MealPlanId,
        TrackingDate = t.TrackingDate,
        TotalCalories = t.TotalCalories,
        TotalProtein = t.TotalProtein, TotalCarbs = t.TotalCarbs, TotalFat = t.TotalFat,
        WaterIntakeLiters = t.WaterIntakeLiters, Notes = t.Notes, CreatedAt = t.CreatedAt
    };
}
