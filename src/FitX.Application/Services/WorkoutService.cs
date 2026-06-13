using FitX.Application.Common;
using FitX.Application.DTOs.Workout;
using FitX.Application.Interfaces;
using FitX.Domain.Entities;
using FitX.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace FitX.Application.Services;

public interface IWorkoutService
{
    Task<PagedResult<WorkoutPlanDto>> GetAllAsync(PageQuery query, long? traineeId, bool? templatesOnly, CancellationToken ct = default);
    Task<Result<WorkoutPlanDto>> GetByIdAsync(long id, CancellationToken ct = default);
    Task<Result<WorkoutPlanDto>> CreateAsync(CreateWorkoutPlanRequest request, CancellationToken ct = default);
    Task<Result<WorkoutPlanDto>> UpdateAsync(long id, UpdateWorkoutPlanRequest request, CancellationToken ct = default);
    Task<Result> DeleteAsync(long id, CancellationToken ct = default);
    Task<Result> LogExerciseAsync(LogExerciseRequest request, CancellationToken ct = default);

    // WorkoutDay-level operations
    Task<PagedResult<WorkoutDayListItemDto>> GetDaysAsync(WorkoutDayQuery query, CancellationToken ct = default);
    Task<Result<WorkoutDayListItemDto>> GetDayByIdAsync(long id, CancellationToken ct = default);
    Task<Result<WorkoutDayListItemDto>> CreateDayAsync(CreateDayRequest request, CancellationToken ct = default);
    Task<Result<WorkoutDayListItemDto>> UpdateDayAsync(long id, UpdateDayRequest request, CancellationToken ct = default);
    Task<Result> DeleteDayAsync(long id, CancellationToken ct = default);

    // WorkoutExercise (per-day exercise line) operations
    Task<PagedResult<WorkoutExerciseListItemDto>> GetExerciseLinesAsync(WorkoutExerciseQuery query, CancellationToken ct = default);
    Task<Result<WorkoutExerciseListItemDto>> GetExerciseLineByIdAsync(long id, CancellationToken ct = default);
    Task<Result<WorkoutExerciseListItemDto>> CreateExerciseLineAsync(CreateExerciseLineRequest request, CancellationToken ct = default);
    Task<Result<WorkoutExerciseListItemDto>> UpdateExerciseLineAsync(long id, UpdateExerciseLineRequest request, CancellationToken ct = default);
    Task<Result> DeleteExerciseLineAsync(long id, CancellationToken ct = default);

    // Trainee per-set workflow
    Task<Result<TraineeDayDto>> GetTraineeDayAsync(long workoutDayId, CancellationToken ct = default);
    Task<Result<SetLogDto>> LogSetAsync(LogSetRequest request, CancellationToken ct = default);

    /// <summary>
    /// Trainee-facing workout history. Returns one entry per calendar date the
    /// trainee logged any set on, newest first. Limited to <paramref name="days"/>
    /// of look-back (clamped 1–365).
    /// </summary>
    Task<Result<List<WorkoutSessionHistoryDto>>> GetMyHistoryAsync(int days, CancellationToken ct = default);
}

public class WorkoutService : IWorkoutService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _user;
    private readonly IAuditLogger _audit;

    public WorkoutService(IApplicationDbContext db, ICurrentUserService user, IAuditLogger audit)
    {
        _db = db;
        _user = user;
        _audit = audit;
    }

    public async Task<PagedResult<WorkoutPlanDto>> GetAllAsync(PageQuery query, long? traineeId, bool? templatesOnly, CancellationToken ct = default)
    {
        var q = _db.WorkoutPlans.AsNoTracking().AsQueryable();
        if (_user.GymId.HasValue) q = q.Where(p => p.GymId == _user.GymId);
        if (traineeId.HasValue) q = q.Where(p => p.TraineeId == traineeId);
        if (templatesOnly == true) q = q.Where(p => p.IsTemplate);
        if (!string.IsNullOrWhiteSpace(query.Search)) q = q.Where(p => p.Title.Contains(query.Search));

        var total = await q.CountAsync(ct);
        var items = await q
            .OrderByDescending(p => p.CreatedAt)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(p => new WorkoutPlanDto
            {
                Id = p.Id,
                GymId = p.GymId,
                CoachId = p.CoachId,
                CoachName = p.Coach.User != null ? p.Coach.User.FullName : null,
                TraineeId = p.TraineeId,
                TraineeName = p.Trainee.User != null ? p.Trainee.User.FullName : null,
                Title = p.Title,
                Notes = p.Notes,
                StartDate = p.StartDate,
                EndDate = p.EndDate,
                IsTemplate = p.IsTemplate,
                CreatedAt = p.CreatedAt
            })
            .ToListAsync(ct);

        return PagedResult<WorkoutPlanDto>.Create(items, query.Page, query.PageSize, total);
    }

    public async Task<Result<WorkoutPlanDto>> GetByIdAsync(long id, CancellationToken ct = default)
    {
        var p = await _db.WorkoutPlans
            .AsNoTracking()
            .Include(p => p.Coach).ThenInclude(c => c.User)
            .Include(p => p.Trainee).ThenInclude(t => t.User)
            .Include(p => p.WorkoutDays).ThenInclude(d => d.WorkoutExercises).ThenInclude(e => e.Exercise)
            .FirstOrDefaultAsync(p => p.Id == id, ct);

        if (p == null) return Result<WorkoutPlanDto>.Failure("Workout plan not found");
        if (_user.GymId.HasValue && p.GymId != _user.GymId)
            return Result<WorkoutPlanDto>.Failure("Access denied");

        return Result<WorkoutPlanDto>.Success(MapDto(p));
    }

    public async Task<Result<WorkoutPlanDto>> CreateAsync(CreateWorkoutPlanRequest request, CancellationToken ct = default)
    {
        if (!_user.GymId.HasValue) return Result<WorkoutPlanDto>.Failure("Gym context required");
        if (!_user.CoachId.HasValue && _user.Role != UserRole.Admin && _user.Role != UserRole.SuperAdmin)
            return Result<WorkoutPlanDto>.Failure("Coach context required");

        var coachId = _user.CoachId ?? await ResolveAnyCoachAsync(_user.GymId.Value, ct);
        if (coachId == 0) return Result<WorkoutPlanDto>.Failure("No coach available");

        var plan = new WorkoutPlan
        {
            GymId = _user.GymId.Value,
            CoachId = coachId,
            TraineeId = request.TraineeId,
            Title = request.Title,
            Notes = request.Notes,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            IsTemplate = request.IsTemplate,
            CreatedAt = DateTime.UtcNow,
            WorkoutDays = request.Days.Select(d => new WorkoutDay
            {
                DayName = d.DayName,
                SortOrder = d.SortOrder,
                WorkoutExercises = d.Exercises.Select(e => new WorkoutExercise
                {
                    ExerciseId = e.ExerciseId,
                    Sets = e.Sets,
                    Reps = e.Reps,
                    Weight = e.Weight,
                    RestSeconds = e.RestSeconds,
                    Notes = e.Notes,
                    SortOrder = e.SortOrder
                }).ToList()
            }).ToList()
        };

        _db.WorkoutPlans.Add(plan);
        await _db.SaveChangesAsync(ct);
        return await GetByIdAsync(plan.Id, ct);
    }

    public async Task<Result<WorkoutPlanDto>> UpdateAsync(long id, UpdateWorkoutPlanRequest request, CancellationToken ct = default)
    {
        var plan = await _db.WorkoutPlans
            .Include(p => p.WorkoutDays).ThenInclude(d => d.WorkoutExercises)
            .FirstOrDefaultAsync(p => p.Id == id, ct);

        if (plan == null) return Result<WorkoutPlanDto>.Failure("Not found");
        if (_user.GymId.HasValue && plan.GymId != _user.GymId)
            return Result<WorkoutPlanDto>.Failure("Access denied");

        plan.Title = request.Title;
        plan.Notes = request.Notes;
        plan.StartDate = request.StartDate;
        plan.EndDate = request.EndDate;
        plan.IsTemplate = request.IsTemplate;
        plan.TraineeId = request.TraineeId;

        await _db.SaveChangesAsync(ct);
        return await GetByIdAsync(id, ct);
    }

    public async Task<Result> DeleteAsync(long id, CancellationToken ct = default)
    {
        var p = await _db.WorkoutPlans.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (p == null) return Result.Failure("Not found");
        if (_user.GymId.HasValue && p.GymId != _user.GymId)
            return Result.Failure("Access denied");

        _db.WorkoutPlans.Remove(p);
        await _db.SaveChangesAsync(ct);

        await _audit.LogAsync("WorkoutPlan.Delete", "WorkoutPlan", id, new
        {
            p.Title, p.GymId, p.CoachId, p.TraineeId, p.IsTemplate
        }, ct);

        return Result.Success();
    }

    public async Task<Result> LogExerciseAsync(LogExerciseRequest request, CancellationToken ct = default)
    {
        if (!_user.GymId.HasValue) return Result.Failure("Gym context required");
        if (!_user.TraineeId.HasValue) return Result.Failure("Trainee context required");

        var log = new ExerciseLog
        {
            GymId = _user.GymId.Value,
            TraineeId = _user.TraineeId.Value,
            WorkoutExerciseId = request.WorkoutExerciseId,
            ActualSets = request.ActualSets,
            ActualReps = request.ActualReps,
            ActualWeight = request.ActualWeight,
            Completed = request.Completed,
            LoggedAt = DateTime.UtcNow
        };
        _db.ExerciseLogs.Add(log);
        await _db.SaveChangesAsync(ct);
        return Result.Success();
    }

    private async Task<long> ResolveAnyCoachAsync(long gymId, CancellationToken ct)
    {
        return await _db.Coaches.Where(c => c.GymId == gymId).Select(c => c.Id).FirstOrDefaultAsync(ct);
    }

    // ---------- WorkoutDay CRUD ----------

    public async Task<PagedResult<WorkoutDayListItemDto>> GetDaysAsync(WorkoutDayQuery query, CancellationToken ct = default)
    {
        var q = _db.WorkoutDays.AsNoTracking().AsQueryable();

        if (_user.GymId.HasValue)
            q = q.Where(d => d.WorkoutPlan.GymId == _user.GymId);

        if (query.WorkoutPlanId.HasValue)
            q = q.Where(d => d.WorkoutPlanId == query.WorkoutPlanId);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var s = query.Search.Trim();
            q = q.Where(d =>
                d.DayName.Contains(s) ||
                d.WorkoutPlan.Title.Contains(s));
        }

        var total = await q.CountAsync(ct);

        var items = await q
            .OrderBy(d => d.WorkoutPlanId).ThenBy(d => d.SortOrder)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Include(d => d.WorkoutPlan).ThenInclude(p => p.Gym)
            .Select(d => new WorkoutDayListItemDto
            {
                Id = d.Id,
                WorkoutPlanId = d.WorkoutPlanId,
                PlanTitle = d.WorkoutPlan.Title,
                GymId = d.WorkoutPlan.GymId,
                GymName = d.WorkoutPlan.Gym != null ? d.WorkoutPlan.Gym.Name : null,
                DayName = d.DayName,
                SortOrder = d.SortOrder,
                ExerciseCount = d.WorkoutExercises.Count
            })
            .ToListAsync(ct);

        return PagedResult<WorkoutDayListItemDto>.Create(items, query.Page, query.PageSize, total);
    }

    public async Task<Result<WorkoutDayListItemDto>> GetDayByIdAsync(long id, CancellationToken ct = default)
    {
        var d = await LoadDayAsync(id, ct);
        if (d == null) return Result<WorkoutDayListItemDto>.Failure("Day not found");
        if (!CanAccessDay(d)) return Result<WorkoutDayListItemDto>.Failure("Access denied");
        return Result<WorkoutDayListItemDto>.Success(MapDayDto(d));
    }

    public async Task<Result<WorkoutDayListItemDto>> CreateDayAsync(CreateDayRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.DayName))
            return Result<WorkoutDayListItemDto>.Failure("Day name is required");

        var plan = await _db.WorkoutPlans.FirstOrDefaultAsync(p => p.Id == request.WorkoutPlanId, ct);
        if (plan == null) return Result<WorkoutDayListItemDto>.Failure("Workout plan not found");
        if (_user.GymId.HasValue && plan.GymId != _user.GymId)
            return Result<WorkoutDayListItemDto>.Failure("Access denied");

        var day = new WorkoutDay
        {
            WorkoutPlanId = request.WorkoutPlanId,
            DayName = request.DayName.Trim(),
            SortOrder = request.SortOrder
        };
        _db.WorkoutDays.Add(day);
        await _db.SaveChangesAsync(ct);

        var loaded = await LoadDayAsync(day.Id, ct);
        return Result<WorkoutDayListItemDto>.Success(MapDayDto(loaded!));
    }

    public async Task<Result<WorkoutDayListItemDto>> UpdateDayAsync(long id, UpdateDayRequest request, CancellationToken ct = default)
    {
        var day = await _db.WorkoutDays
            .Include(d => d.WorkoutPlan)
            .FirstOrDefaultAsync(d => d.Id == id, ct);
        if (day == null) return Result<WorkoutDayListItemDto>.Failure("Day not found");
        if (!CanAccessDay(day)) return Result<WorkoutDayListItemDto>.Failure("Access denied");

        if (string.IsNullOrWhiteSpace(request.DayName))
            return Result<WorkoutDayListItemDto>.Failure("Day name is required");

        if (request.WorkoutPlanId != day.WorkoutPlanId)
        {
            var newPlan = await _db.WorkoutPlans.FirstOrDefaultAsync(p => p.Id == request.WorkoutPlanId, ct);
            if (newPlan == null) return Result<WorkoutDayListItemDto>.Failure("New workout plan not found");
            if (_user.GymId.HasValue && newPlan.GymId != _user.GymId)
                return Result<WorkoutDayListItemDto>.Failure("Cannot move day to a plan outside your gym");
            day.WorkoutPlanId = request.WorkoutPlanId;
        }

        day.DayName = request.DayName.Trim();
        day.SortOrder = request.SortOrder;

        await _db.SaveChangesAsync(ct);

        var loaded = await LoadDayAsync(day.Id, ct);
        return Result<WorkoutDayListItemDto>.Success(MapDayDto(loaded!));
    }

    public async Task<Result> DeleteDayAsync(long id, CancellationToken ct = default)
    {
        var day = await _db.WorkoutDays
            .Include(d => d.WorkoutPlan)
            .Include(d => d.WorkoutExercises)
            .FirstOrDefaultAsync(d => d.Id == id, ct);
        if (day == null) return Result.Failure("Day not found");
        if (!CanAccessDay(day)) return Result.Failure("Access denied");

        if (day.WorkoutExercises.Count > 0)
            return Result.Failure($"Cannot delete: this day has {day.WorkoutExercises.Count} exercise(s). Remove them first.");

        _db.WorkoutDays.Remove(day);
        await _db.SaveChangesAsync(ct);
        return Result.Success();
    }

    private async Task<WorkoutDay?> LoadDayAsync(long id, CancellationToken ct) =>
        await _db.WorkoutDays
            .Include(d => d.WorkoutPlan).ThenInclude(p => p.Gym)
            .Include(d => d.WorkoutExercises)
            .FirstOrDefaultAsync(d => d.Id == id, ct);

    private bool CanAccessDay(WorkoutDay d) =>
        !_user.GymId.HasValue || (d.WorkoutPlan != null && d.WorkoutPlan.GymId == _user.GymId);

    private static WorkoutDayListItemDto MapDayDto(WorkoutDay d) => new()
    {
        Id = d.Id,
        WorkoutPlanId = d.WorkoutPlanId,
        PlanTitle = d.WorkoutPlan?.Title,
        GymId = d.WorkoutPlan?.GymId,
        GymName = d.WorkoutPlan?.Gym?.Name,
        DayName = d.DayName,
        SortOrder = d.SortOrder,
        ExerciseCount = d.WorkoutExercises?.Count ?? 0
    };

    // ---------- WorkoutExercise (per-day exercise line) CRUD ----------

    public async Task<PagedResult<WorkoutExerciseListItemDto>> GetExerciseLinesAsync(WorkoutExerciseQuery query, CancellationToken ct = default)
    {
        var q = _db.WorkoutExercises.AsNoTracking().AsQueryable();

        // Scope by gym via parent plan.
        if (_user.GymId.HasValue)
            q = q.Where(w => w.WorkoutDay.WorkoutPlan.GymId == _user.GymId);

        if (query.WorkoutDayId.HasValue) q = q.Where(w => w.WorkoutDayId == query.WorkoutDayId);
        if (query.WorkoutPlanId.HasValue) q = q.Where(w => w.WorkoutDay.WorkoutPlanId == query.WorkoutPlanId);
        if (query.ExerciseId.HasValue) q = q.Where(w => w.ExerciseId == query.ExerciseId);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var s = query.Search.Trim();
            q = q.Where(w =>
                w.Exercise.Name.Contains(s) ||
                (w.Notes != null && w.Notes.Contains(s)) ||
                w.WorkoutDay.DayName.Contains(s) ||
                w.WorkoutDay.WorkoutPlan.Title.Contains(s));
        }

        var total = await q.CountAsync(ct);

        var items = await q
            .OrderBy(w => w.WorkoutDay.WorkoutPlanId)
                .ThenBy(w => w.WorkoutDay.SortOrder)
                .ThenBy(w => w.SortOrder)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Include(w => w.Exercise)
            .Include(w => w.WorkoutDay).ThenInclude(d => d.WorkoutPlan).ThenInclude(p => p.Gym)
            .Include(w => w.SetTargets)
            .Select(w => new WorkoutExerciseListItemDto
            {
                Id = w.Id,
                WorkoutDayId = w.WorkoutDayId,
                DayName = w.WorkoutDay.DayName,
                WorkoutPlanId = w.WorkoutDay.WorkoutPlanId,
                PlanTitle = w.WorkoutDay.WorkoutPlan.Title,
                GymId = w.WorkoutDay.WorkoutPlan.GymId,
                GymName = w.WorkoutDay.WorkoutPlan.Gym != null ? w.WorkoutDay.WorkoutPlan.Gym.Name : null,
                ExerciseId = w.ExerciseId,
                ExerciseName = w.Exercise.Name,
                ExerciseImageUrl = w.Exercise.ImageUrl,
                Sets = w.Sets,
                Reps = w.Reps,
                Weight = w.Weight,
                RestSeconds = w.RestSeconds,
                Notes = w.Notes,
                SortOrder = w.SortOrder,
                SetTargets = w.SetTargets
                    .OrderBy(s => s.SetNumber)
                    .Select(s => new SetTargetDto
                    {
                        Id = s.Id, SetNumber = s.SetNumber,
                        TargetReps = s.TargetReps, TargetWeight = s.TargetWeight, Notes = s.Notes
                    }).ToList()
            })
            .ToListAsync(ct);

        return PagedResult<WorkoutExerciseListItemDto>.Create(items, query.Page, query.PageSize, total);
    }

    public async Task<Result<WorkoutExerciseListItemDto>> GetExerciseLineByIdAsync(long id, CancellationToken ct = default)
    {
        var loaded = await LoadLineAsync(id, ct);
        if (loaded == null) return Result<WorkoutExerciseListItemDto>.Failure("Workout exercise not found");
        if (!CanAccessLine(loaded)) return Result<WorkoutExerciseListItemDto>.Failure("Access denied");
        return Result<WorkoutExerciseListItemDto>.Success(MapLineDto(loaded));
    }

    public async Task<Result<WorkoutExerciseListItemDto>> CreateExerciseLineAsync(CreateExerciseLineRequest request, CancellationToken ct = default)
    {
        var (day, ok, err) = await ResolveDayAsync(request.WorkoutDayId, ct);
        if (!ok) return Result<WorkoutExerciseListItemDto>.Failure(err!);
        if (request.Sets < 0 || request.Reps < 0)
            return Result<WorkoutExerciseListItemDto>.Failure("Sets/Reps cannot be negative");
        if (request.Weight < 0)
            return Result<WorkoutExerciseListItemDto>.Failure("Weight cannot be negative");

        // Verify exercise exists.
        var exerciseExists = await _db.Exercises.AnyAsync(e => e.Id == request.ExerciseId, ct);
        if (!exerciseExists) return Result<WorkoutExerciseListItemDto>.Failure("Exercise not found");

        // If per-set targets are provided, derive Sets count from them; the line's "regular" weight is left null.
        var normalizedTargets = NormalizeSetTargets(request.SetTargets);
        var line = new WorkoutExercise
        {
            WorkoutDayId = request.WorkoutDayId,
            ExerciseId = request.ExerciseId,
            Sets = normalizedTargets.Count > 0 ? normalizedTargets.Count : request.Sets,
            Reps = request.Reps,
            Weight = normalizedTargets.Count > 0 ? null : request.Weight,
            RestSeconds = request.RestSeconds,
            Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
            SortOrder = request.SortOrder
        };
        foreach (var s in normalizedTargets)
            line.SetTargets.Add(new WorkoutExerciseSet
            {
                SetNumber = s.SetNumber,
                TargetReps = s.TargetReps,
                TargetWeight = s.TargetWeight,
                Notes = string.IsNullOrWhiteSpace(s.Notes) ? null : s.Notes!.Trim()
            });

        _db.WorkoutExercises.Add(line);
        await _db.SaveChangesAsync(ct);

        var loaded = await LoadLineAsync(line.Id, ct);
        return Result<WorkoutExerciseListItemDto>.Success(MapLineDto(loaded!));
    }

    public async Task<Result<WorkoutExerciseListItemDto>> UpdateExerciseLineAsync(long id, UpdateExerciseLineRequest request, CancellationToken ct = default)
    {
        var line = await _db.WorkoutExercises
            .Include(w => w.WorkoutDay).ThenInclude(d => d.WorkoutPlan)
            .Include(w => w.SetTargets)
            .FirstOrDefaultAsync(w => w.Id == id, ct);
        if (line == null) return Result<WorkoutExerciseListItemDto>.Failure("Workout exercise not found");
        if (!CanAccessLine(line)) return Result<WorkoutExerciseListItemDto>.Failure("Access denied");

        if (request.Sets < 0 || request.Reps < 0)
            return Result<WorkoutExerciseListItemDto>.Failure("Sets/Reps cannot be negative");
        if (request.Weight < 0)
            return Result<WorkoutExerciseListItemDto>.Failure("Weight cannot be negative");

        // If reassigning to a different day, check access.
        if (request.WorkoutDayId != line.WorkoutDayId)
        {
            var (newDay, ok, err) = await ResolveDayAsync(request.WorkoutDayId, ct);
            if (!ok) return Result<WorkoutExerciseListItemDto>.Failure(err!);
            line.WorkoutDayId = request.WorkoutDayId;
        }

        if (request.ExerciseId != line.ExerciseId)
        {
            var exerciseExists = await _db.Exercises.AnyAsync(e => e.Id == request.ExerciseId, ct);
            if (!exerciseExists) return Result<WorkoutExerciseListItemDto>.Failure("Exercise not found");
            line.ExerciseId = request.ExerciseId;
        }

        // Replace-all per-set targets when caller provided a list (null means "leave them alone").
        if (request.SetTargets != null)
        {
            _db.WorkoutExerciseSets.RemoveRange(line.SetTargets);
            line.SetTargets.Clear();
            var normalized = NormalizeSetTargets(request.SetTargets);
            foreach (var s in normalized)
                line.SetTargets.Add(new WorkoutExerciseSet
                {
                    SetNumber = s.SetNumber,
                    TargetReps = s.TargetReps,
                    TargetWeight = s.TargetWeight,
                    Notes = string.IsNullOrWhiteSpace(s.Notes) ? null : s.Notes!.Trim()
                });

            // When per-set mode is now active, sync top-level Sets count and clear the single weight.
            // When per-set mode is now cleared, fall back to client-supplied Sets/Weight.
            if (normalized.Count > 0)
            {
                line.Sets = normalized.Count;
                line.Weight = null;
            }
            else
            {
                line.Sets = request.Sets;
                line.Weight = request.Weight;
            }
        }
        else
        {
            line.Sets = request.Sets;
            line.Weight = request.Weight;
        }

        line.Reps = request.Reps;
        line.RestSeconds = request.RestSeconds;
        line.Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();
        line.SortOrder = request.SortOrder;

        await _db.SaveChangesAsync(ct);

        var loaded = await LoadLineAsync(line.Id, ct);
        return Result<WorkoutExerciseListItemDto>.Success(MapLineDto(loaded!));
    }

    /// <summary>Strip empty rows and renumber sets 1..N in order.</summary>
    private static List<SetTargetInput> NormalizeSetTargets(IEnumerable<SetTargetInput>? input)
    {
        if (input == null) return new();
        var kept = input
            .Where(s => s.TargetWeight.HasValue || s.TargetReps.HasValue || !string.IsNullOrWhiteSpace(s.Notes))
            .OrderBy(s => s.SetNumber)
            .ToList();
        for (int i = 0; i < kept.Count; i++) kept[i].SetNumber = i + 1;
        return kept;
    }

    public async Task<Result> DeleteExerciseLineAsync(long id, CancellationToken ct = default)
    {
        var line = await _db.WorkoutExercises
            .Include(w => w.WorkoutDay).ThenInclude(d => d.WorkoutPlan)
            .Include(w => w.SetTargets)
            .FirstOrDefaultAsync(w => w.Id == id, ct);
        if (line == null) return Result.Failure("Workout exercise not found");
        if (!CanAccessLine(line)) return Result.Failure("Access denied");

        var hasLogs = await _db.ExerciseLogs.AnyAsync(l => l.WorkoutExerciseId == id, ct)
                   || await _db.WorkoutExerciseSetLogs.AnyAsync(l => l.WorkoutExerciseId == id, ct);
        if (hasLogs)
            return Result.Failure("Cannot delete: this exercise has logged sets from a trainee. Remove logs first or keep as historical.");

        // Cascade per-set targets manually (FK is NO_ACTION).
        if (line.SetTargets.Count > 0)
            _db.WorkoutExerciseSets.RemoveRange(line.SetTargets);

        _db.WorkoutExercises.Remove(line);
        await _db.SaveChangesAsync(ct);
        return Result.Success();
    }

    private async Task<(WorkoutDay? day, bool ok, string? err)> ResolveDayAsync(long dayId, CancellationToken ct)
    {
        var day = await _db.WorkoutDays
            .Include(d => d.WorkoutPlan)
            .FirstOrDefaultAsync(d => d.Id == dayId, ct);
        if (day == null) return (null, false, "Workout day not found");
        if (_user.GymId.HasValue && day.WorkoutPlan.GymId != _user.GymId)
            return (null, false, "Access denied");
        return (day, true, null);
    }

    private async Task<WorkoutExercise?> LoadLineAsync(long id, CancellationToken ct) =>
        await _db.WorkoutExercises
            .Include(w => w.Exercise)
            .Include(w => w.WorkoutDay).ThenInclude(d => d.WorkoutPlan).ThenInclude(p => p.Gym)
            .Include(w => w.SetTargets)
            .FirstOrDefaultAsync(w => w.Id == id, ct);

    private bool CanAccessLine(WorkoutExercise w) =>
        !_user.GymId.HasValue || (w.WorkoutDay?.WorkoutPlan != null && w.WorkoutDay.WorkoutPlan.GymId == _user.GymId);

    private static WorkoutExerciseListItemDto MapLineDto(WorkoutExercise w) => new()
    {
        Id = w.Id,
        WorkoutDayId = w.WorkoutDayId,
        DayName = w.WorkoutDay?.DayName,
        WorkoutPlanId = w.WorkoutDay?.WorkoutPlanId ?? 0,
        PlanTitle = w.WorkoutDay?.WorkoutPlan?.Title,
        GymId = w.WorkoutDay?.WorkoutPlan?.GymId,
        GymName = w.WorkoutDay?.WorkoutPlan?.Gym?.Name,
        ExerciseId = w.ExerciseId,
        ExerciseName = w.Exercise?.Name ?? string.Empty,
        ExerciseImageUrl = w.Exercise?.ImageUrl,
        Sets = w.Sets,
        Reps = w.Reps,
        Weight = w.Weight,
        RestSeconds = w.RestSeconds,
        Notes = w.Notes,
        SortOrder = w.SortOrder,
        SetTargets = (w.SetTargets ?? Enumerable.Empty<WorkoutExerciseSet>())
            .OrderBy(s => s.SetNumber)
            .Select(s => new SetTargetDto
            {
                Id = s.Id, SetNumber = s.SetNumber,
                TargetReps = s.TargetReps, TargetWeight = s.TargetWeight, Notes = s.Notes
            }).ToList()
    };

    private static WorkoutPlanDto MapDto(WorkoutPlan p) => new()
    {
        Id = p.Id,
        GymId = p.GymId,
        CoachId = p.CoachId,
        CoachName = p.Coach?.User?.FullName,
        TraineeId = p.TraineeId,
        TraineeName = p.Trainee?.User?.FullName,
        Title = p.Title,
        Notes = p.Notes,
        StartDate = p.StartDate,
        EndDate = p.EndDate,
        IsTemplate = p.IsTemplate,
        CreatedAt = p.CreatedAt,
        Days = p.WorkoutDays.OrderBy(d => d.SortOrder).Select(d => new WorkoutDayDto
        {
            Id = d.Id,
            DayName = d.DayName,
            SortOrder = d.SortOrder,
            Exercises = d.WorkoutExercises.OrderBy(e => e.SortOrder).Select(e => new WorkoutExerciseDto
            {
                Id = e.Id,
                ExerciseId = e.ExerciseId,
                ExerciseName = e.Exercise?.Name ?? string.Empty,
                ExerciseImageUrl = e.Exercise?.ImageUrl,
                Sets = e.Sets,
                Reps = e.Reps,
                Weight = e.Weight,
                RestSeconds = e.RestSeconds,
                Notes = e.Notes,
                SortOrder = e.SortOrder
            }).ToList()
        }).ToList()
    };

    // ---------- Trainee per-set workflow ----------

    public async Task<Result<TraineeDayDto>> GetTraineeDayAsync(long workoutDayId, CancellationToken ct = default)
    {
        if (!_user.TraineeId.HasValue) return Result<TraineeDayDto>.Failure("Trainee context required");
        var traineeId = _user.TraineeId.Value;

        var day = await _db.WorkoutDays.AsNoTracking()
            .Include(d => d.WorkoutPlan)
            .Include(d => d.WorkoutExercises).ThenInclude(w => w.Exercise)
            .Include(d => d.WorkoutExercises).ThenInclude(w => w.SetTargets)
            .FirstOrDefaultAsync(d => d.Id == workoutDayId, ct);
        if (day == null) return Result<TraineeDayDto>.Failure("Day not found");
        if (_user.GymId.HasValue && day.WorkoutPlan.GymId != _user.GymId)
            return Result<TraineeDayDto>.Failure("Access denied");
        if (day.WorkoutPlan.TraineeId != traineeId)
            return Result<TraineeDayDto>.Failure("This day is not assigned to you");

        var exerciseIds = day.WorkoutExercises.Select(w => w.Id).ToList();

        // For each (WorkoutExerciseId, SetNumber), get the trainee's most recent prior log (history).
        // Also fetch any logs from "today" (same calendar day) — those count as the current in-progress session.
        var todayStart = DateTime.UtcNow.Date;
        var allLogs = await _db.WorkoutExerciseSetLogs.AsNoTracking()
            .Where(l => exerciseIds.Contains(l.WorkoutExerciseId) && l.TraineeId == traineeId)
            .OrderByDescending(l => l.LoggedAt)
            .ToListAsync(ct);

        var result = new TraineeDayDto
        {
            WorkoutDayId = day.Id,
            DayName = day.DayName,
            PlanTitle = day.WorkoutPlan.Title,
            Exercises = day.WorkoutExercises
                .OrderBy(w => w.SortOrder)
                .Select(w => BuildTraineeLine(w, allLogs, todayStart))
                .ToList()
        };
        return Result<TraineeDayDto>.Success(result);
    }

    private static TraineeExerciseLineDto BuildTraineeLine(WorkoutExercise w, List<WorkoutExerciseSetLog> allLogs, DateTime todayStart)
    {
        var byThisExercise = allLogs.Where(l => l.WorkoutExerciseId == w.Id).ToList();
        // Build the prescribed set list — per-set targets if any, otherwise expand single Weight × Sets.
        var prescribed = w.SetTargets != null && w.SetTargets.Count > 0
            ? w.SetTargets.OrderBy(s => s.SetNumber)
                .Select(s => new TraineeSetViewDto
                {
                    SetNumber = s.SetNumber,
                    TargetReps = s.TargetReps ?? w.Reps,
                    TargetWeight = s.TargetWeight
                }).ToList()
            : Enumerable.Range(1, Math.Max(1, w.Sets))
                .Select(n => new TraineeSetViewDto
                {
                    SetNumber = n,
                    TargetReps = w.Reps,
                    TargetWeight = w.Weight
                }).ToList();

        foreach (var set in prescribed)
        {
            // Prior history: most recent log for this set BEFORE today.
            var prior = byThisExercise
                .Where(l => l.SetNumber == set.SetNumber && l.LoggedAt < todayStart)
                .OrderByDescending(l => l.LoggedAt)
                .FirstOrDefault();
            if (prior != null)
            {
                set.PreviousWeight = prior.ActualWeight;
                set.PreviousReps = prior.ActualReps;
                set.PreviousLoggedAt = prior.LoggedAt;
            }

            // Today's in-progress log if any.
            var todays = byThisExercise
                .Where(l => l.SetNumber == set.SetNumber && l.LoggedAt >= todayStart)
                .OrderByDescending(l => l.LoggedAt)
                .FirstOrDefault();
            if (todays != null)
            {
                set.ActualWeight = todays.ActualWeight;
                set.ActualReps = todays.ActualReps;
                set.Completed = todays.Completed;
            }
        }

        return new TraineeExerciseLineDto
        {
            Id = w.Id,
            ExerciseId = w.ExerciseId,
            ExerciseName = w.Exercise?.Name ?? string.Empty,
            ExerciseImageUrl = w.Exercise?.ImageUrl,
            Notes = w.Notes,
            RestSeconds = w.RestSeconds,
            SortOrder = w.SortOrder,
            Sets = prescribed
        };
    }

    public async Task<Result<SetLogDto>> LogSetAsync(LogSetRequest request, CancellationToken ct = default)
    {
        if (!_user.GymId.HasValue) return Result<SetLogDto>.Failure("Gym context required");
        if (!_user.TraineeId.HasValue) return Result<SetLogDto>.Failure("Trainee context required");
        if (request.SetNumber <= 0) return Result<SetLogDto>.Failure("SetNumber must be ≥ 1");

        // Verify the workout exercise belongs to a plan assigned to this trainee.
        var line = await _db.WorkoutExercises.AsNoTracking()
            .Include(w => w.WorkoutDay).ThenInclude(d => d.WorkoutPlan)
            .FirstOrDefaultAsync(w => w.Id == request.WorkoutExerciseId, ct);
        if (line == null) return Result<SetLogDto>.Failure("Workout exercise not found");
        if (line.WorkoutDay.WorkoutPlan.GymId != _user.GymId) return Result<SetLogDto>.Failure("Access denied");
        if (line.WorkoutDay.WorkoutPlan.TraineeId != _user.TraineeId)
            return Result<SetLogDto>.Failure("This exercise is not assigned to you");

        // Upsert "today's" log for (set, trainee). Multiple updates within the same day overwrite the same row.
        var todayStart = DateTime.UtcNow.Date;
        var existing = await _db.WorkoutExerciseSetLogs
            .Where(l => l.WorkoutExerciseId == request.WorkoutExerciseId
                     && l.TraineeId == _user.TraineeId
                     && l.SetNumber == request.SetNumber
                     && l.LoggedAt >= todayStart)
            .FirstOrDefaultAsync(ct);

        if (existing != null)
        {
            existing.ActualReps = request.ActualReps;
            existing.ActualWeight = request.ActualWeight;
            existing.Completed = request.Completed;
            existing.LoggedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(ct);
            return Result<SetLogDto>.Success(MapSetLog(existing));
        }

        var log = new WorkoutExerciseSetLog
        {
            GymId = _user.GymId.Value,
            TraineeId = _user.TraineeId.Value,
            WorkoutExerciseId = request.WorkoutExerciseId,
            SetNumber = request.SetNumber,
            ActualReps = request.ActualReps,
            ActualWeight = request.ActualWeight,
            Completed = request.Completed,
            LoggedAt = DateTime.UtcNow
        };
        _db.WorkoutExerciseSetLogs.Add(log);
        await _db.SaveChangesAsync(ct);
        return Result<SetLogDto>.Success(MapSetLog(log));
    }

    private static SetLogDto MapSetLog(WorkoutExerciseSetLog l) => new()
    {
        Id = l.Id,
        WorkoutExerciseId = l.WorkoutExerciseId,
        SetNumber = l.SetNumber,
        ActualReps = l.ActualReps,
        ActualWeight = l.ActualWeight,
        Completed = l.Completed,
        LoggedAt = l.LoggedAt
    };

    // ---------- Workout history (Stage 20) ----------

    public async Task<Result<List<WorkoutSessionHistoryDto>>> GetMyHistoryAsync(int days, CancellationToken ct = default)
    {
        if (!_user.TraineeId.HasValue)
            return Result<List<WorkoutSessionHistoryDto>>.Failure("Trainee context required");

        days = Math.Clamp(days, 1, 365);
        var from = DateTime.UtcNow.Date.AddDays(-days + 1);
        var traineeId = _user.TraineeId.Value;

        // One round-trip pulls every log row in the window with the exercise eager-loaded.
        // Grouping happens in-memory — much simpler than trying to express the full
        // 3-level shape in a single LINQ projection.
        var logs = await _db.WorkoutExerciseSetLogs.AsNoTracking()
            .Where(l => l.TraineeId == traineeId && l.LoggedAt >= from)
            .Include(l => l.WorkoutExercise).ThenInclude(w => w.Exercise)
            .OrderByDescending(l => l.LoggedAt)
            .ToListAsync(ct);

        var sessions = logs
            .GroupBy(l => DateOnly.FromDateTime(l.LoggedAt.Date))
            .OrderByDescending(g => g.Key)
            .Select(dayGroup =>
            {
                var exercises = dayGroup
                    .GroupBy(l => new { l.WorkoutExerciseId, l.WorkoutExercise.ExerciseId })
                    .Select(exGroup =>
                    {
                        var sets = exGroup
                            .OrderBy(l => l.SetNumber)
                            .Select(l => new SetHistoryDto
                            {
                                SetNumber = l.SetNumber,
                                ActualReps = l.ActualReps,
                                ActualWeight = l.ActualWeight,
                                Completed = l.Completed
                            })
                            .ToList();
                        var firstWithExercise = exGroup.First();
                        return new WorkoutExerciseHistoryDto
                        {
                            ExerciseId = exGroup.Key.ExerciseId,
                            ExerciseName = firstWithExercise.WorkoutExercise.Exercise?.Name ?? "—",
                            ImageUrl = firstWithExercise.WorkoutExercise.Exercise?.ImageUrl,
                            SetsCompleted = exGroup.Count(s => s.Completed),
                            HeaviestWeight = exGroup.Max(s => s.ActualWeight),
                            BestReps = exGroup.Max(s => s.ActualReps),
                            Volume = exGroup.Sum(s => (s.ActualWeight ?? 0m) * (s.ActualReps ?? 0)),
                            Sets = sets
                        };
                    })
                    .OrderByDescending(e => e.Volume)
                    .ToList();

                return new WorkoutSessionHistoryDto
                {
                    Date = dayGroup.Key,
                    TotalSets = dayGroup.Count(),
                    CompletedSets = dayGroup.Count(l => l.Completed),
                    TotalVolume = exercises.Sum(e => e.Volume),
                    Exercises = exercises
                };
            })
            .ToList();

        return Result<List<WorkoutSessionHistoryDto>>.Success(sessions);
    }
}
