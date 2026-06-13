using FitX.Application.Common;
using FitX.Application.DTOs.Assessment;
using FitX.Application.Interfaces;
using FitX.Domain.Entities;
using FitX.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace FitX.Application.Services;

public interface IAssessmentService
{
    Task<PagedResult<AssessmentDto>> GetAllAsync(AssessmentQuery query, CancellationToken ct = default);
    Task<Result<AssessmentDto>> GetByIdAsync(long id, CancellationToken ct = default);
    /// <summary>Fetch the *current trainee's* most recent assessment, or null when none exists.</summary>
    Task<Result<AssessmentDto?>> GetMineAsync(CancellationToken ct = default);
    /// <summary>Build a prefill payload from existing assessment + Users row.</summary>
    Task<Result<AssessmentPrefillDto>> GetPrefillAsync(long? userId, CancellationToken ct = default);
    Task<Result<AssessmentDto>> CreateAsync(CreateAssessmentRequest request, CancellationToken ct = default);
    Task<Result<AssessmentDto>> UpdateAsync(long id, UpdateAssessmentRequest request, CancellationToken ct = default);
    Task<Result> DeleteAsync(long id, CancellationToken ct = default);
}

public class AssessmentService : IAssessmentService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _user;
    private readonly IAuditLogger _audit;

    public AssessmentService(IApplicationDbContext db, ICurrentUserService user, IAuditLogger audit)
    {
        _db = db;
        _user = user;
        _audit = audit;
    }

    public async Task<PagedResult<AssessmentDto>> GetAllAsync(AssessmentQuery query, CancellationToken ct = default)
    {
        var q = _db.Assessments.AsNoTracking()
            .Include(a => a.User).ThenInclude(u => u.Gym)
            .AsQueryable();

        // Multi-tenant scope: non-SuperAdmin sees only their gym's users.
        if (_user.GymId.HasValue && _user.Role != UserRole.SuperAdmin)
            q = q.Where(a => a.User.GymId == _user.GymId);

        if (query.GymId.HasValue) q = q.Where(a => a.User.GymId == query.GymId);
        if (query.UserId.HasValue) q = q.Where(a => a.UserId == query.UserId);
        if (!string.IsNullOrWhiteSpace(query.FitnessGoal))
            q = q.Where(a => a.FitnessGoal == query.FitnessGoal);
        if (!string.IsNullOrWhiteSpace(query.ExperienceLevel))
            q = q.Where(a => a.ExperienceLevel == query.ExperienceLevel);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var s = query.Search.Trim();
            q = q.Where(a =>
                a.User.FullName.Contains(s) ||
                a.User.PhoneNumber.Contains(s) ||
                (a.User.Email != null && a.User.Email.Contains(s)) ||
                (a.FitnessGoal != null && a.FitnessGoal.Contains(s)) ||
                (a.WorkoutPlace != null && a.WorkoutPlace.Contains(s)));
        }

        var total = await q.CountAsync(ct);
        var items = await q
            .OrderByDescending(a => a.CreatedAt)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(a => MapDto(a))
            .ToListAsync(ct);

        return PagedResult<AssessmentDto>.Create(items, query.Page, query.PageSize, total);
    }

    public async Task<Result<AssessmentDto>> GetByIdAsync(long id, CancellationToken ct = default)
    {
        var a = await LoadAsync(id, ct);
        if (a == null) return Result<AssessmentDto>.Failure("Assessment not found");
        if (!CanRead(a)) return Result<AssessmentDto>.Failure("Access denied");
        return Result<AssessmentDto>.Success(MapDto(a));
    }

    public async Task<Result<AssessmentDto?>> GetMineAsync(CancellationToken ct = default)
    {
        if (!_user.UserId.HasValue) return Result<AssessmentDto?>.Failure("Not signed in");
        var a = await _db.Assessments.AsNoTracking()
            .Include(x => x.User).ThenInclude(u => u.Gym)
            .Where(x => x.UserId == _user.UserId)
            .OrderByDescending(x => x.CreatedAt)
            .FirstOrDefaultAsync(ct);
        return Result<AssessmentDto?>.Success(a == null ? null : MapDto(a));
    }

    public async Task<Result<AssessmentPrefillDto>> GetPrefillAsync(long? userId, CancellationToken ct = default)
    {
        var targetUserId = ResolveTargetUserId(userId);
        if (targetUserId == 0) return Result<AssessmentPrefillDto>.Failure("User id required");

        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == targetUserId, ct);
        if (user == null) return Result<AssessmentPrefillDto>.Failure("User not found");
        if (!CanReadForUser(user)) return Result<AssessmentPrefillDto>.Failure("Access denied");

        var existing = await _db.Assessments.AsNoTracking()
            .Where(a => a.UserId == targetUserId)
            .OrderByDescending(a => a.CreatedAt)
            .FirstOrDefaultAsync(ct);

        var dto = new AssessmentPrefillDto
        {
            HasExistingAssessment = existing != null,
            ExistingAssessmentId = existing?.Id,

            // Existing wins, otherwise fall back to Users values.
            Age = existing?.Age ?? user.Age,
            Height = existing?.Height ?? (user.Height.HasValue ? (decimal?)user.Height.Value : null),
            CurrentWeight = existing?.CurrentWeight ?? (user.Weight.HasValue ? (decimal?)user.Weight.Value : null),
            TargetWeight = existing?.TargetWeight,
            Gender = existing?.Gender ?? user.Gender,
            FitnessGoal = existing?.FitnessGoal ?? user.Target,
            ExperienceLevel = existing?.ExperienceLevel ?? user.LevelOfExperience,

            WorkoutDaysPerWeek = existing?.WorkoutDaysPerWeek,
            WorkoutPlace = existing?.WorkoutPlace,
            HasEquipment = existing?.HasEquipment,
            EquipmentDetails = existing?.EquipmentDetails,
            HasInjuries = existing?.HasInjuries,
            InjuryDetails = existing?.InjuryDetails,
            DietType = existing?.DietType,
            SleepHours = existing?.SleepHours,
            ActivityLevel = existing?.ActivityLevel,
            Notes = existing?.Notes
        };
        return Result<AssessmentPrefillDto>.Success(dto);
    }

    public async Task<Result<AssessmentDto>> CreateAsync(CreateAssessmentRequest request, CancellationToken ct = default)
    {
        var targetUserId = ResolveTargetUserId(request.UserId);
        if (targetUserId == 0) return Result<AssessmentDto>.Failure("User id required");

        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == targetUserId, ct);
        if (user == null) return Result<AssessmentDto>.Failure("User not found");
        if (!CanWriteForUser(user)) return Result<AssessmentDto>.Failure("Access denied");

        if (string.IsNullOrWhiteSpace(request.WorkoutPlace)) return Result<AssessmentDto>.Failure("Workout place is required");
        if (string.IsNullOrWhiteSpace(request.ActivityLevel)) return Result<AssessmentDto>.Failure("Activity level is required");

        var entity = new Assessment
        {
            UserId = targetUserId,
            WorkoutDaysPerWeek = request.WorkoutDaysPerWeek,
            WorkoutPlace = request.WorkoutPlace.Trim(),
            HasEquipment = request.HasEquipment,
            EquipmentDetails = NullIfBlank(request.EquipmentDetails),
            HasInjuries = request.HasInjuries,
            InjuryDetails = NullIfBlank(request.InjuryDetails),
            DietType = NullIfBlank(request.DietType),
            SleepHours = request.SleepHours,
            ActivityLevel = request.ActivityLevel.Trim(),
            FitnessGoal = NullIfBlank(request.FitnessGoal),
            ExperienceLevel = NullIfBlank(request.ExperienceLevel),
            CurrentWeight = request.CurrentWeight,
            TargetWeight = request.TargetWeight,
            Height = request.Height,
            Age = request.Age,
            Gender = NullIfBlank(request.Gender),
            Notes = NullIfBlank(request.Notes),
            CreatedAt = DateTime.UtcNow
        };
        _db.Assessments.Add(entity);
        await _db.SaveChangesAsync(ct);

        // Mirror snapshot stats back onto Users so the rest of the app can read them
        // from the canonical place without joining to Assessments.
        await MirrorToUsersAsync(targetUserId, entity, ct);

        var loaded = await LoadAsync(entity.Id, ct);
        return Result<AssessmentDto>.Success(MapDto(loaded!));
    }

    public async Task<Result<AssessmentDto>> UpdateAsync(long id, UpdateAssessmentRequest request, CancellationToken ct = default)
    {
        var entity = await _db.Assessments
            .Include(a => a.User)
            .FirstOrDefaultAsync(a => a.Id == id, ct);
        if (entity == null) return Result<AssessmentDto>.Failure("Assessment not found");
        if (!CanWrite(entity)) return Result<AssessmentDto>.Failure("Access denied");

        if (string.IsNullOrWhiteSpace(request.WorkoutPlace)) return Result<AssessmentDto>.Failure("Workout place is required");
        if (string.IsNullOrWhiteSpace(request.ActivityLevel)) return Result<AssessmentDto>.Failure("Activity level is required");

        entity.WorkoutDaysPerWeek = request.WorkoutDaysPerWeek;
        entity.WorkoutPlace = request.WorkoutPlace.Trim();
        entity.HasEquipment = request.HasEquipment;
        entity.EquipmentDetails = NullIfBlank(request.EquipmentDetails);
        entity.HasInjuries = request.HasInjuries;
        entity.InjuryDetails = NullIfBlank(request.InjuryDetails);
        entity.DietType = NullIfBlank(request.DietType);
        entity.SleepHours = request.SleepHours;
        entity.ActivityLevel = request.ActivityLevel.Trim();
        entity.FitnessGoal = NullIfBlank(request.FitnessGoal);
        entity.ExperienceLevel = NullIfBlank(request.ExperienceLevel);
        entity.CurrentWeight = request.CurrentWeight;
        entity.TargetWeight = request.TargetWeight;
        entity.Height = request.Height;
        entity.Age = request.Age;
        entity.Gender = NullIfBlank(request.Gender);
        entity.Notes = NullIfBlank(request.Notes);
        entity.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);

        // Keep Users in sync with the latest snapshot.
        await MirrorToUsersAsync(entity.UserId, entity, ct);

        var loaded = await LoadAsync(entity.Id, ct);
        return Result<AssessmentDto>.Success(MapDto(loaded!));
    }

    public async Task<Result> DeleteAsync(long id, CancellationToken ct = default)
    {
        var entity = await _db.Assessments
            .Include(a => a.User)
            .FirstOrDefaultAsync(a => a.Id == id, ct);
        if (entity == null) return Result.Failure("Assessment not found");
        if (!CanWrite(entity)) return Result.Failure("Access denied");

        _db.Assessments.Remove(entity);
        await _db.SaveChangesAsync(ct);

        await _audit.LogAsync("Assessment.Delete", "Assessment", id, new
        {
            TargetUserId = entity.UserId,
            GymId = entity.User?.GymId,
            entity.FitnessGoal,
            entity.ExperienceLevel
        }, ct);

        return Result.Success();
    }

    // ---------- helpers ----------

    private long ResolveTargetUserId(long? requested)
    {
        // Trainees can only act on themselves regardless of what they sent.
        if (_user.Role == UserRole.Trainee) return _user.UserId ?? 0;
        // Admin/Coach/SuperAdmin can pass a specific user; default to themselves.
        return requested ?? _user.UserId ?? 0;
    }

    private bool CanRead(Assessment a) => CanReadForUser(a.User);

    private bool CanReadForUser(Users target)
    {
        // SuperAdmin reads everything.
        if (_user.Role == UserRole.SuperAdmin) return true;
        // Gym staff read their gym's users.
        if ((_user.Role == UserRole.Admin || _user.Role == UserRole.Coach) && _user.GymId.HasValue)
            return target.GymId == _user.GymId;
        // Trainees read their own.
        return _user.UserId == target.Id;
    }

    private bool CanWrite(Assessment a) => CanWriteForUser(a.User);

    private bool CanWriteForUser(Users target)
    {
        // SuperAdmin / Admin / Coach can write within their gym; SuperAdmin everywhere.
        if (_user.Role == UserRole.SuperAdmin) return true;
        if ((_user.Role == UserRole.Admin || _user.Role == UserRole.Coach) && _user.GymId.HasValue)
            return target.GymId == _user.GymId;
        // Trainee can only write their own.
        return _user.UserId == target.Id;
    }

    private async Task<Assessment?> LoadAsync(long id, CancellationToken ct) =>
        await _db.Assessments.AsNoTracking()
            .Include(a => a.User).ThenInclude(u => u.Gym)
            .FirstOrDefaultAsync(a => a.Id == id, ct);

    private async Task MirrorToUsersAsync(long userId, Assessment a, CancellationToken ct)
    {
        var u = await _db.Users.FirstOrDefaultAsync(x => x.Id == userId, ct);
        if (u == null) return;

        // Only overwrite fields the assessment actually provided.
        if (a.Age.HasValue) u.Age = a.Age;
        if (a.Height.HasValue) u.Height = (int)Math.Round(a.Height.Value);
        if (a.CurrentWeight.HasValue) u.Weight = (int)Math.Round(a.CurrentWeight.Value);
        if (!string.IsNullOrWhiteSpace(a.Gender)) u.Gender = a.Gender;
        if (!string.IsNullOrWhiteSpace(a.FitnessGoal)) u.Target = a.FitnessGoal;
        if (!string.IsNullOrWhiteSpace(a.ExperienceLevel)) u.LevelOfExperience = a.ExperienceLevel;

        await _db.SaveChangesAsync(ct);
    }

    private static string? NullIfBlank(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    private static AssessmentDto MapDto(Assessment a) => new()
    {
        Id = a.Id,
        UserId = a.UserId,
        UserFullName = a.User?.FullName,
        UserPhone = a.User?.PhoneNumber,
        UserEmail = a.User?.Email,
        GymId = a.User?.GymId,
        GymName = a.User?.Gym?.Name,
        WorkoutDaysPerWeek = a.WorkoutDaysPerWeek,
        WorkoutPlace = a.WorkoutPlace,
        HasEquipment = a.HasEquipment,
        EquipmentDetails = a.EquipmentDetails,
        HasInjuries = a.HasInjuries,
        InjuryDetails = a.InjuryDetails,
        DietType = a.DietType,
        SleepHours = a.SleepHours,
        ActivityLevel = a.ActivityLevel,
        FitnessGoal = a.FitnessGoal,
        ExperienceLevel = a.ExperienceLevel,
        CurrentWeight = a.CurrentWeight,
        TargetWeight = a.TargetWeight,
        Height = a.Height,
        Age = a.Age,
        Gender = a.Gender,
        Notes = a.Notes,
        CreatedAt = a.CreatedAt,
        UpdatedAt = a.UpdatedAt
    };
}
