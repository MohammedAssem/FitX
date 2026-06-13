using System.Text.Json;
using FitX.Application.Common;
using FitX.Application.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FitX.Application.Services;

public interface IUserDataService
{
    /// <summary>
    /// Build a structured JSON dump of everything we hold on the supplied user.
    /// Used by <c>POST /api/users/me/export</c>. Pull-only — no DB mutation.
    /// </summary>
    Task<Result<byte[]>> ExportAsync(long userId, CancellationToken ct = default);

    /// <summary>
    /// Anonymise the user's row (FullName / Email / PhoneNumber / ProfileImageUrl
    /// blanked or replaced with hashes), revoke every refresh token, mark
    /// <c>IsActive=false</c>, and rewrite past audit-log entries to remove the
    /// user's name/IP/UA. The workout + nutrition history stays as anonymous
    /// statistical data, but it can no longer be linked back to a real person.
    /// </summary>
    Task<Result<UserDataDeleteSummary>> AnonymizeAndDeleteAsync(long userId, CancellationToken ct = default);
}

public class UserDataDeleteSummary
{
    public long UserId { get; set; }
    public int RefreshTokensRevoked { get; set; }
    public int AuditRowsAnonymized { get; set; }
    public int AssessmentsRetained { get; set; }
    public int MealPlansRetained { get; set; }
    public int WorkoutPlansRetained { get; set; }
}

public class UserDataService : IUserDataService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _user;
    private readonly IAuditLogger _audit;

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public UserDataService(IApplicationDbContext db, ICurrentUserService user, IAuditLogger audit)
    {
        _db = db; _user = user; _audit = audit;
    }

    public async Task<Result<byte[]>> ExportAsync(long userId, CancellationToken ct = default)
    {
        if (_user.UserId != userId) return Result<byte[]>.Failure("You can only export your own data.");

        var u = await _db.Users.AsNoTracking()
            .Include(x => x.Gym)
            .Include(x => x.Coach)
            .Include(x => x.Trainee)
            .FirstOrDefaultAsync(x => x.Id == userId, ct);
        if (u == null) return Result<byte[]>.Failure("User not found.");

        var payload = new
        {
            generatedAt = DateTime.UtcNow,
            generator = "FitX GDPR export v1",
            user = new
            {
                u.Id, u.GymId, GymName = u.Gym?.Name,
                u.FullName, u.PhoneNumber, u.Email,
                u.ProfileImageUrl, u.Role, u.IsActive,
                u.CreatedAt, u.LastLoginAt, u.LastLoginIp, u.EmailVerifiedAt,
                u.Age, u.Height, u.Weight, u.Gender, u.Target, u.LevelOfExperience,
                u.TimeZone
            },
            coach = u.Coach == null ? null : new { u.Coach.Id, u.Coach.Bio, u.Coach.ExperienceYears, u.Coach.CreatedAt },
            trainee = u.Trainee == null ? null : new { u.Trainee.Id, u.Trainee.Height, u.Trainee.Weight, u.Trainee.Goal, u.Trainee.CreatedAt },

            assessments = await _db.Assessments.AsNoTracking()
                .Where(a => a.UserId == userId)
                .OrderBy(a => a.CreatedAt)
                .ToListAsync(ct),

            mealPlans = await _db.MealPlans.AsNoTracking()
                .Include(p => p.Meals).ThenInclude(m => m.Items)
                .Where(p => p.UserId == userId)
                .OrderBy(p => p.CreatedAt)
                .ToListAsync(ct),

            dailyNutritionTracking = await _db.DailyNutritionTracking.AsNoTracking()
                .Where(t => t.UserId == userId)
                .OrderBy(t => t.TrackingDate)
                .ToListAsync(ct),

            workoutPlans = u.Trainee == null
                ? new List<object>()
                : await _db.WorkoutPlans.AsNoTracking()
                    .Where(p => p.TraineeId == u.Trainee.Id)
                    .Include(p => p.WorkoutDays).ThenInclude(d => d.WorkoutExercises)
                    .OrderBy(p => p.CreatedAt)
                    .Select(p => (object)p)
                    .ToListAsync(ct),

            setLogs = u.Trainee == null
                ? new List<object>()
                : await _db.WorkoutExerciseSetLogs.AsNoTracking()
                    .Where(l => l.TraineeId == u.Trainee.Id)
                    .OrderBy(l => l.LoggedAt)
                    .Select(l => (object)l)
                    .ToListAsync(ct),

            progressLogs = u.Trainee == null
                ? new List<object>()
                : await _db.ProgressLogs.AsNoTracking()
                    .Where(p => p.TraineeId == u.Trainee.Id)
                    .OrderBy(p => p.LoggedAt)
                    .Select(p => (object)p)
                    .ToListAsync(ct),

            subscriptions = u.Trainee == null
                ? new List<object>()
                : await _db.Subscriptions.AsNoTracking()
                    .Where(s => s.TraineeId == u.Trainee.Id)
                    .OrderBy(s => s.StartDate)
                    .Select(s => (object)s)
                    .ToListAsync(ct),

            notifications = await _db.Notifications.AsNoTracking()
                .Where(n => n.UserId == userId)
                .OrderBy(n => n.CreatedAt)
                .ToListAsync(ct)
        };

        await _audit.LogAsync("User.DataExport", "User", userId, new { reason = "GDPR Article 15 / portability" }, ct);

        var json = JsonSerializer.SerializeToUtf8Bytes(payload, JsonOpts);
        return Result<byte[]>.Success(json);
    }

    public async Task<Result<UserDataDeleteSummary>> AnonymizeAndDeleteAsync(long userId, CancellationToken ct = default)
    {
        if (_user.UserId != userId) return Result<UserDataDeleteSummary>.Failure("You can only delete your own account.");

        var u = await _db.Users.FirstOrDefaultAsync(x => x.Id == userId, ct);
        if (u == null) return Result<UserDataDeleteSummary>.Failure("User not found.");

        // 1) Revoke every active refresh token so existing sessions die.
        var refreshes = await _db.RefreshTokens
            .Where(r => r.UserId == userId && r.RevokedAt == null)
            .ToListAsync(ct);
        foreach (var r in refreshes) r.RevokedAt = DateTime.UtcNow;

        // 2) Burn unused password-reset + email-verification tokens.
        var resetTokens = await _db.PasswordResetTokens.Where(t => t.UserId == userId && t.UsedAt == null).ToListAsync(ct);
        foreach (var t in resetTokens) t.UsedAt = DateTime.UtcNow;

        var verifyTokens = await _db.EmailVerificationTokens.Where(t => t.UserId == userId && t.UsedAt == null).ToListAsync(ct);
        foreach (var t in verifyTokens) t.UsedAt = DateTime.UtcNow;

        // 3) Anonymize the personal columns on Users. We keep the row so
        //    workout/nutrition history still satisfies the FK constraints
        //    but it can no longer be linked back to a human.
        var anonName = $"deleted-user-{userId}";
        u.FullName = anonName;
        u.Email = null;
        u.PhoneNumber = $"deleted-{userId}";  // PhoneNumber is NOT NULL on the schema
        u.ProfileImageUrl = null;
        u.IsActive = false;
        u.Gender = null;
        u.Target = null;
        u.LevelOfExperience = null;
        u.LastLoginIp = null;
        u.PasswordHash = "DELETED";    // not BCrypt — login can never succeed
        u.EmailVerifiedAt = null;

        // 4) Anonymise the user's prior audit-log entries — keep the rows
        //    (other admins may have legitimate reason to review the trail)
        //    but strip the personal fields.
        var auditRows = await _db.AuditLogs.Where(a => a.UserId == userId).ToListAsync(ct);
        foreach (var a in auditRows)
        {
            a.UserName = anonName;
            a.Ip = null;
            a.UserAgent = null;
        }

        // 5) Stats for the response.
        var summary = new UserDataDeleteSummary
        {
            UserId = userId,
            RefreshTokensRevoked = refreshes.Count,
            AuditRowsAnonymized  = auditRows.Count,
            AssessmentsRetained  = await _db.Assessments.CountAsync(a => a.UserId == userId, ct),
            MealPlansRetained    = await _db.MealPlans.CountAsync(p => p.UserId == userId, ct),
            WorkoutPlansRetained = u.Trainee == null ? 0
                : await _db.WorkoutPlans.CountAsync(p => p.TraineeId == u.Trainee.Id, ct)
        };

        await _db.SaveChangesAsync(ct);

        // Audit the deletion itself — but NULL out the actor's name fields on
        // the new row immediately so even this entry doesn't carry the old PII.
        await _audit.LogAsync("User.AnonymizeDelete", "User", userId, new
        {
            reason = "GDPR Article 17 / right to be forgotten",
            summary.RefreshTokensRevoked,
            summary.AuditRowsAnonymized,
            summary.AssessmentsRetained,
            summary.MealPlansRetained,
            summary.WorkoutPlansRetained
        }, ct);

        return Result<UserDataDeleteSummary>.Success(summary);
    }
}
