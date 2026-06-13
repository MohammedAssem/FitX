using FitX.Application.DTOs.Reports;
using FitX.Application.Interfaces;
using FitX.Domain.Entities;
using FitX.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace FitX.Application.Services;

public interface IReportsService
{
    Task<ReportsBundleDto> GetBundleAsync(ReportQuery query, CancellationToken ct = default);
    Task<KpiOverviewDto> GetKpisAsync(ReportQuery query, CancellationToken ct = default);
    Task<HealthMonitorsDto> GetHealthAsync(ReportQuery query, CancellationToken ct = default);
    Task<TrendsDto> GetTrendsAsync(ReportQuery query, CancellationToken ct = default);
    Task<LeaderboardsDto> GetLeaderboardsAsync(ReportQuery query, CancellationToken ct = default);
    Task<SegmentationDto> GetSegmentationAsync(ReportQuery query, CancellationToken ct = default);
    Task<EngagementHeatmapDto> GetHeatmapAsync(ReportQuery query, CancellationToken ct = default);
    Task<SecurityAiDto> GetSecurityAiAsync(ReportQuery query, CancellationToken ct = default);
    Task<List<GymLookupRowDto>> GetGymLookupAsync(CancellationToken ct = default);
}

/// <summary>
/// Read-only aggregation service powering the SuperAdmin /reports dashboard.
///
/// Design notes:
///   • Every method is AsNoTracking-friendly and returns flat DTOs.
///   • Each call resolves the window (From/To + previous-period window) ONCE
///     via <see cref="ResolveWindow"/>, then re-uses the resolved values.
///   • GymId is honoured everywhere — when set, all aggregations are scoped to
///     that single gym so the same page works for "all gyms" and drill-down.
///   • Group-by-date for trend series runs SERVER-SIDE on the date portion
///     of the timestamp column so SQL Server can hit the right index.
/// </summary>
public class ReportsService : IReportsService
{
    private readonly IApplicationDbContext _db;

    public ReportsService(IApplicationDbContext db) => _db = db;

    // -----------------------------------------------------------------
    // Common helpers
    // -----------------------------------------------------------------

    /// <summary>
    /// Normalise window inputs: default to last 30 days, clamp insanely large
    /// ranges, and compute the prior-period window of the same length for
    /// delta math. All values are UTC.
    /// </summary>
    private static (DateTime From, DateTime To, DateTime PrevFrom, DateTime PrevTo) ResolveWindow(ReportQuery q)
    {
        var to   = q.To   ?? DateTime.UtcNow;
        var from = q.From ?? to.AddDays(-30);
        if (from >= to) from = to.AddDays(-30);

        // Hard ceiling at 366 days — anything bigger is almost certainly a
        // mistake and would scan entire tables.
        if ((to - from).TotalDays > 366) from = to.AddDays(-366);

        var span = to - from;
        var prevTo = from;
        var prevFrom = from - span;

        return (from, to, prevFrom, prevTo);
    }

    private IQueryable<T> ScopedByGym<T>(IQueryable<T> q, long? gymId, Func<T, long> gymSelector) where T : class
        => gymId.HasValue ? q.Where(x => gymSelector(x) == gymId.Value) : q;

    /// <summary>
    /// Fill in zero entries for every date in the [from, to) window so charts
    /// show continuous lines instead of gaps. Inputs are expected to already
    /// be aggregated by date.
    /// </summary>
    private static List<TimePointDto> DenseSeries(IEnumerable<TimePointDto> sparse, DateTime from, DateTime to)
    {
        var map = sparse.ToDictionary(p => p.Date, p => p.Value);
        var result = new List<TimePointDto>();
        var startDate = DateOnly.FromDateTime(from.Date);
        var endDate   = DateOnly.FromDateTime(to.Date);
        for (var d = startDate; d <= endDate; d = d.AddDays(1))
            result.Add(new TimePointDto { Date = d, Value = map.TryGetValue(d, out var v) ? v : 0m });
        return result;
    }

    // -----------------------------------------------------------------
    // One-shot bundle (used by the page's first load)
    // -----------------------------------------------------------------

    public async Task<ReportsBundleDto> GetBundleAsync(ReportQuery query, CancellationToken ct = default)
    {
        var (from, to, prevFrom, prevTo) = ResolveWindow(query);
        var resolved = new ReportQuery { From = from, To = to, GymId = query.GymId, Compare = query.Compare };

        // We run these sequentially against a single DbContext because most EF
        // providers do NOT support multiple active result sets on one context.
        var kpis     = await GetKpisAsync(resolved, ct);
        var health   = await GetHealthAsync(resolved, ct);
        var trends   = await GetTrendsAsync(resolved, ct);
        var boards   = await GetLeaderboardsAsync(resolved, ct);
        var segments = await GetSegmentationAsync(resolved, ct);
        var heatmap  = await GetHeatmapAsync(resolved, ct);
        var security = await GetSecurityAiAsync(resolved, ct);

        return new ReportsBundleDto
        {
            Window = new ReportWindowDto
            {
                From = from,
                To = to,
                ComparePreviousFrom = prevFrom,
                ComparePreviousTo = prevTo,
                GymId = query.GymId,
                GeneratedAt = DateTime.UtcNow
            },
            Kpis = kpis,
            Health = health,
            Trends = trends,
            Leaderboards = boards,
            Segmentation = segments,
            Heatmap = heatmap,
            Security = security
        };
    }

    // -----------------------------------------------------------------
    // Zone 1: KPI tiles
    // -----------------------------------------------------------------

    public async Task<KpiOverviewDto> GetKpisAsync(ReportQuery query, CancellationToken ct = default)
    {
        var (from, to, prevFrom, prevTo) = ResolveWindow(query);
        var gymId = query.GymId;

        // ----- MRR (sum of active subscription price, this month) -----
        var today = DateOnly.FromDateTime(DateTime.UtcNow.Date);
        var prevMonthStart = DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(-1).Date);

        var activeSubsQ = _db.Subscriptions.AsNoTracking()
            .Where(s => s.Status == (int)SubscriptionStatusValue.Active
                     && s.StartDate <= today && s.EndDate >= today);
        if (gymId.HasValue) activeSubsQ = activeSubsQ.Where(s => s.GymId == gymId.Value);
        var mrr = await activeSubsQ.SumAsync(s => (decimal?)s.Price ?? 0m, ct);

        var prevSubsQ = _db.Subscriptions.AsNoTracking()
            .Where(s => s.Status == (int)SubscriptionStatusValue.Active
                     && s.StartDate <= prevMonthStart && s.EndDate >= prevMonthStart);
        if (gymId.HasValue) prevSubsQ = prevSubsQ.Where(s => s.GymId == gymId.Value);
        var prevMrr = await prevSubsQ.SumAsync(s => (decimal?)s.Price ?? 0m, ct);

        var paymentsQ = _db.Payments.AsNoTracking()
            .Where(p => p.PaidAt >= from && p.PaidAt < to);
        if (gymId.HasValue) paymentsQ = paymentsQ.Where(p => p.Subscription.GymId == gymId.Value);
        var revenueByDay = await paymentsQ
            .GroupBy(p => DateOnly.FromDateTime(p.PaidAt.Date))
            .Select(g => new TimePointDto { Date = g.Key, Value = g.Sum(p => p.Amount) })
            .ToListAsync(ct);

        // ----- Active gyms -----
        var gymsQ = _db.Gyms.AsNoTracking().Where(g => g.IsActive);
        if (gymId.HasValue) gymsQ = gymsQ.Where(g => g.Id == gymId.Value);
        var activeGyms = await gymsQ.CountAsync(ct);
        var activeGymsPrev = activeGyms; // No history table for IsActive; surface current value as both.

        // ----- Active users (DAU/MAU heuristic: distinct trainees with any set log in window) -----
        var setLogsQ = _db.WorkoutExerciseSetLogs.AsNoTracking()
            .Where(l => l.LoggedAt >= from && l.LoggedAt < to);
        if (gymId.HasValue) setLogsQ = setLogsQ.Where(l => l.GymId == gymId.Value);
        var activeUsers = await setLogsQ.Select(l => l.TraineeId).Distinct().CountAsync(ct);

        var setLogsPrevQ = _db.WorkoutExerciseSetLogs.AsNoTracking()
            .Where(l => l.LoggedAt >= prevFrom && l.LoggedAt < prevTo);
        if (gymId.HasValue) setLogsPrevQ = setLogsPrevQ.Where(l => l.GymId == gymId.Value);
        var activeUsersPrev = await setLogsPrevQ.Select(l => l.TraineeId).Distinct().CountAsync(ct);

        var dauByDay = await setLogsQ
            .GroupBy(l => DateOnly.FromDateTime(l.LoggedAt.Date))
            .Select(g => new TimePointDto { Date = g.Key, Value = g.Select(l => l.TraineeId).Distinct().Count() })
            .ToListAsync(ct);

        // ----- Net trainee growth (new − churned) -----
        var newTraineesQ = _db.Trainees.AsNoTracking().Where(t => t.CreatedAt >= from && t.CreatedAt < to);
        if (gymId.HasValue) newTraineesQ = newTraineesQ.Where(t => t.GymId == gymId.Value);
        var newTrainees = await newTraineesQ.CountAsync(ct);

        var churnedQ = _db.Subscriptions.AsNoTracking()
            .Where(s => s.Status == (int)SubscriptionStatusValue.Expired
                     && s.EndDate >= DateOnly.FromDateTime(from) && s.EndDate < DateOnly.FromDateTime(to));
        if (gymId.HasValue) churnedQ = churnedQ.Where(s => s.GymId == gymId.Value);
        var churned = await churnedQ.Select(s => s.TraineeId).Distinct().CountAsync(ct);

        var netGrowth = newTrainees - churned;

        var newTraineesPrevQ = _db.Trainees.AsNoTracking().Where(t => t.CreatedAt >= prevFrom && t.CreatedAt < prevTo);
        if (gymId.HasValue) newTraineesPrevQ = newTraineesPrevQ.Where(t => t.GymId == gymId.Value);
        var newPrev = await newTraineesPrevQ.CountAsync(ct);
        var netGrowthPrev = newPrev; // cheap approximation

        var traineeGrowthByDay = await newTraineesQ
            .GroupBy(t => DateOnly.FromDateTime(t.CreatedAt.Date))
            .Select(g => new TimePointDto { Date = g.Key, Value = g.Count() })
            .ToListAsync(ct);

        // ----- Workout sessions (distinct trainee+date pair) -----
        var sessionsRaw = await setLogsQ
            .Select(l => new { l.TraineeId, Day = DateOnly.FromDateTime(l.LoggedAt.Date) })
            .Distinct()
            .ToListAsync(ct);
        var sessionsCount = sessionsRaw.Count;
        var sessionsByDay = sessionsRaw
            .GroupBy(x => x.Day)
            .Select(g => new TimePointDto { Date = g.Key, Value = g.Count() })
            .OrderBy(p => p.Date)
            .ToList();

        var sessionsPrev = await setLogsPrevQ
            .Select(l => new { l.TraineeId, Day = DateOnly.FromDateTime(l.LoggedAt.Date) })
            .Distinct()
            .CountAsync(ct);

        // ----- ARPU (avg active subscription value) -----
        var arpu = await activeSubsQ.AverageAsync(s => (decimal?)s.Price ?? 0m, ct);
        var arpuPrev = await prevSubsQ.AverageAsync(s => (decimal?)s.Price ?? 0m, ct);

        return new KpiOverviewDto
        {
            Mrr = new KpiTileDto
            {
                Key = "mrr", Label = "MRR",
                Value = mrr, PreviousValue = prevMrr,
                Unit = "USD", Format = "money",
                Spark = DenseSeries(revenueByDay, from, to)
            },
            ActiveGyms = new KpiTileDto
            {
                Key = "active_gyms", Label = "Active Gyms",
                Value = activeGyms, PreviousValue = activeGymsPrev,
                Unit = "", Format = "count",
                Spark = new List<TimePointDto>()
            },
            ActiveUsers = new KpiTileDto
            {
                Key = "active_users", Label = "Active Users",
                Value = activeUsers, PreviousValue = activeUsersPrev,
                Unit = "", Format = "count",
                Spark = DenseSeries(dauByDay, from, to)
            },
            NetTraineeGrowth = new KpiTileDto
            {
                Key = "trainee_growth", Label = "Net Trainee Growth",
                Value = netGrowth, PreviousValue = netGrowthPrev,
                Unit = "", Format = "count",
                Spark = DenseSeries(traineeGrowthByDay, from, to)
            },
            WorkoutSessions = new KpiTileDto
            {
                Key = "sessions", Label = "Workout Sessions",
                Value = sessionsCount, PreviousValue = sessionsPrev,
                Unit = "", Format = "count",
                Spark = DenseSeries(sessionsByDay, from, to)
            },
            AvgSubscriptionValue = new KpiTileDto
            {
                Key = "arpu", Label = "Avg Subscription",
                Value = arpu, PreviousValue = arpuPrev,
                Unit = "USD", Format = "money",
                Spark = new List<TimePointDto>()
            }
        };
    }

    // -----------------------------------------------------------------
    // Zone 2: Health monitors
    // -----------------------------------------------------------------

    public async Task<HealthMonitorsDto> GetHealthAsync(ReportQuery query, CancellationToken ct = default)
    {
        var gymId = query.GymId;
        var today = DateOnly.FromDateTime(DateTime.UtcNow.Date);
        var horizon = today.AddDays(30);

        // Expiring soon — active subs whose EndDate ∈ [today, today+30].
        var expiringQ = _db.Subscriptions.AsNoTracking()
            .Where(s => s.Status == (int)SubscriptionStatusValue.Active
                     && s.EndDate >= today && s.EndDate <= horizon);
        if (gymId.HasValue) expiringQ = expiringQ.Where(s => s.GymId == gymId.Value);

        var expiringCount = await expiringQ.CountAsync(ct);
        var atRiskRevenue = await expiringQ.SumAsync(s => (decimal?)s.Price ?? 0m, ct);
        var expiringTop = await expiringQ
            .OrderBy(s => s.EndDate)
            .Take(10)
            .Select(s => new ExpiringSubRowDto
            {
                SubscriptionId = s.Id,
                TraineeName = s.Trainee.User.FullName,
                GymName = s.Gym.Name,
                EndDate = s.EndDate,
                Price = s.Price,
                Currency = s.Currency
            })
            .ToListAsync(ct);

        // Churn-risk gyms — gyms whose active-sub count this month dropped ≥10% vs last month.
        var thisMonthCounts = await _db.Subscriptions.AsNoTracking()
            .Where(s => s.Status == (int)SubscriptionStatusValue.Active
                     && s.StartDate <= today && s.EndDate >= today)
            .GroupBy(s => s.GymId)
            .Select(g => new { GymId = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        var lastMonthDate = today.AddMonths(-1);
        var lastMonthCounts = await _db.Subscriptions.AsNoTracking()
            .Where(s => s.Status == (int)SubscriptionStatusValue.Active
                     && s.StartDate <= lastMonthDate && s.EndDate >= lastMonthDate)
            .GroupBy(s => s.GymId)
            .Select(g => new { GymId = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        var prevMap = lastMonthCounts.ToDictionary(x => x.GymId, x => x.Count);
        var churnRisk = thisMonthCounts.Count(t =>
            prevMap.TryGetValue(t.GymId, out var prev) && prev > 0 && (t.Count * 1.0 / prev) < 0.9);

        // Contact backlog — open tickets + oldest.
        var openContacts = await _db.ContactUs.AsNoTracking()
            .Where(c => !c.IsHandled
                     && (!gymId.HasValue || c.GymId == gymId.Value))
            .ToListAsync(ct);
        var oldestDays = openContacts.Count == 0 ? 0
            : (int)Math.Floor((DateTime.UtcNow - openContacts.Min(c => c.CreatedAt)).TotalDays);

        // Locked accounts.
        var now = DateTime.UtcNow;
        var lockedQ = _db.Users.AsNoTracking().Where(u => u.LockoutUntil != null && u.LockoutUntil > now);
        if (gymId.HasValue) lockedQ = lockedQ.Where(u => u.GymId == gymId.Value);
        var locked = await lockedQ.CountAsync(ct);

        // Stale-expired (background job lag indicator).
        var staleQ = _db.Subscriptions.AsNoTracking()
            .Where(s => s.Status == (int)SubscriptionStatusValue.Active && s.EndDate < today);
        if (gymId.HasValue) staleQ = staleQ.Where(s => s.GymId == gymId.Value);
        var stale = await staleQ.CountAsync(ct);

        // Unverified emails older than 7 days.
        var weekAgo = now.AddDays(-7);
        var unverifiedQ = _db.Users.AsNoTracking()
            .Where(u => u.EmailVerifiedAt == null && u.CreatedAt < weekAgo);
        if (gymId.HasValue) unverifiedQ = unverifiedQ.Where(u => u.GymId == gymId.Value);
        var unverified = await unverifiedQ.CountAsync(ct);

        // Pending users / subs.
        var pendingUsersQ = _db.Users.AsNoTracking().Where(u => !u.IsActive);
        if (gymId.HasValue) pendingUsersQ = pendingUsersQ.Where(u => u.GymId == gymId.Value);
        var pendingUsers = await pendingUsersQ.CountAsync(ct);

        var pendingSubsQ = _db.Subscriptions.AsNoTracking()
            .Where(s => s.Status == (int)SubscriptionStatusValue.Pending);
        if (gymId.HasValue) pendingSubsQ = pendingSubsQ.Where(s => s.GymId == gymId.Value);
        var pendingSubs = await pendingSubsQ.CountAsync(ct);

        return new HealthMonitorsDto
        {
            ExpiringSoon = new ExpiringSubscriptionsDto
            {
                Count = expiringCount,
                AtRiskRevenue = atRiskRevenue,
                Top = expiringTop
            },
            ChurnRiskGyms = churnRisk,
            ContactBacklog = new ContactBacklogDto
            {
                Open = openContacts.Count,
                OldestDays = oldestDays
            },
            LockedAccounts = locked,
            StaleExpiredSubs = stale,
            UnverifiedEmails = unverified,
            PendingUsers = pendingUsers,
            PendingSubscriptions = pendingSubs
        };
    }

    // -----------------------------------------------------------------
    // Zone 3: Trends
    // -----------------------------------------------------------------

    public async Task<TrendsDto> GetTrendsAsync(ReportQuery query, CancellationToken ct = default)
    {
        var (from, to, _, _) = ResolveWindow(query);
        var gymId = query.GymId;

        // Revenue.
        var paymentsQ = _db.Payments.AsNoTracking().Where(p => p.PaidAt >= from && p.PaidAt < to);
        if (gymId.HasValue) paymentsQ = paymentsQ.Where(p => p.Subscription.GymId == gymId.Value);
        var revenue = await paymentsQ
            .GroupBy(p => DateOnly.FromDateTime(p.PaidAt.Date))
            .Select(g => new TimePointDto { Date = g.Key, Value = g.Sum(p => p.Amount) })
            .ToListAsync(ct);

        // User growth split by role (1=SuperAdmin, 2=Admin, 3=Coach, 4=Trainee).
        var usersQ = _db.Users.AsNoTracking().Where(u => u.CreatedAt >= from && u.CreatedAt < to);
        if (gymId.HasValue) usersQ = usersQ.Where(u => u.GymId == gymId.Value);
        var usersByDayRole = await usersQ
            .GroupBy(u => new { Day = DateOnly.FromDateTime(u.CreatedAt.Date), u.Role })
            .Select(g => new { g.Key.Day, g.Key.Role, Count = g.Count() })
            .ToListAsync(ct);
        var trainees = usersByDayRole.Where(x => x.Role == 4)
            .Select(x => new TimePointDto { Date = x.Day, Value = x.Count }).ToList();
        var coaches  = usersByDayRole.Where(x => x.Role == 3)
            .Select(x => new TimePointDto { Date = x.Day, Value = x.Count }).ToList();
        var admins   = usersByDayRole.Where(x => x.Role == 2)
            .Select(x => new TimePointDto { Date = x.Day, Value = x.Count }).ToList();

        // Workout sessions per day.
        var setLogsQ = _db.WorkoutExerciseSetLogs.AsNoTracking().Where(l => l.LoggedAt >= from && l.LoggedAt < to);
        if (gymId.HasValue) setLogsQ = setLogsQ.Where(l => l.GymId == gymId.Value);
        var sessionsRaw = await setLogsQ
            .Select(l => new { l.TraineeId, Day = DateOnly.FromDateTime(l.LoggedAt.Date) })
            .Distinct()
            .ToListAsync(ct);
        var sessions = sessionsRaw
            .GroupBy(x => x.Day)
            .Select(g => new TimePointDto { Date = g.Key, Value = g.Count() })
            .ToList();

        // Volume lifted = Σ(weight × reps).
        var volume = await setLogsQ
            .Where(l => l.ActualWeight != null && l.ActualReps != null)
            .GroupBy(l => DateOnly.FromDateTime(l.LoggedAt.Date))
            .Select(g => new TimePointDto
            {
                Date = g.Key,
                Value = g.Sum(l => (decimal)l.ActualReps! * l.ActualWeight!.Value)
            })
            .ToListAsync(ct);

        // Meal plan adoption (AI vs coach).
        var mpQ = _db.MealPlans.AsNoTracking().Where(m => m.CreatedAt >= from && m.CreatedAt < to);
        if (gymId.HasValue) mpQ = mpQ.Where(m => m.GymId == gymId.Value);
        var mpByDay = await mpQ
            .GroupBy(m => new { Day = DateOnly.FromDateTime(m.CreatedAt.Date), m.IsAiGenerated })
            .Select(g => new { g.Key.Day, g.Key.IsAiGenerated, Count = g.Count() })
            .ToListAsync(ct);
        var aiPlans    = mpByDay.Where(x => x.IsAiGenerated).Select(x => new TimePointDto { Date = x.Day, Value = x.Count }).ToList();
        var coachPlans = mpByDay.Where(x => !x.IsAiGenerated).Select(x => new TimePointDto { Date = x.Day, Value = x.Count }).ToList();

        // Attendance.
        var attendQ = _db.Attendances.AsNoTracking().Where(a => a.CheckInTime >= from && a.CheckInTime < to);
        if (gymId.HasValue) attendQ = attendQ.Where(a => a.GymId == gymId.Value);
        var attendance = await attendQ
            .GroupBy(a => DateOnly.FromDateTime(a.CheckInTime.Date))
            .Select(g => new TimePointDto { Date = g.Key, Value = g.Count() })
            .ToListAsync(ct);

        // Assessments.
        var assQ = _db.Assessments.AsNoTracking().Where(a => a.CreatedAt >= from && a.CreatedAt < to);
        if (gymId.HasValue) assQ = assQ.Where(a => a.User.GymId == gymId.Value);
        var assessments = await assQ
            .GroupBy(a => DateOnly.FromDateTime(a.CreatedAt.Date))
            .Select(g => new TimePointDto { Date = g.Key, Value = g.Count() })
            .ToListAsync(ct);

        return new TrendsDto
        {
            Revenue = DenseSeries(revenue, from, to),
            UserGrowth = new UserGrowthSeriesDto
            {
                Trainees = DenseSeries(trainees, from, to),
                Coaches  = DenseSeries(coaches, from, to),
                Admins   = DenseSeries(admins, from, to)
            },
            WorkoutSessions = DenseSeries(sessions, from, to),
            VolumeLifted = DenseSeries(volume, from, to),
            MealPlanAdoption = new MealPlanAdoptionSeriesDto
            {
                Ai = DenseSeries(aiPlans, from, to),
                Coach = DenseSeries(coachPlans, from, to)
            },
            Attendance = DenseSeries(attendance, from, to),
            Assessments = DenseSeries(assessments, from, to)
        };
    }

    // -----------------------------------------------------------------
    // Zone 4: Leaderboards
    // -----------------------------------------------------------------

    public async Task<LeaderboardsDto> GetLeaderboardsAsync(ReportQuery query, CancellationToken ct = default)
    {
        var (from, to, _, _) = ResolveWindow(query);
        var gymId = query.GymId;
        var today = DateOnly.FromDateTime(DateTime.UtcNow.Date);

        // Top gyms by MRR.
        var gymsBase = _db.Gyms.AsNoTracking().Where(g => g.IsActive);
        if (gymId.HasValue) gymsBase = gymsBase.Where(g => g.Id == gymId.Value);

        var gymStats = await gymsBase
            .Select(g => new
            {
                g.Id,
                g.Name,
                ActiveSubs = g.Subscriptions.Count(s =>
                    s.Status == (int)SubscriptionStatusValue.Active
                    && s.StartDate <= today && s.EndDate >= today),
                Mrr = g.Subscriptions
                    .Where(s => s.Status == (int)SubscriptionStatusValue.Active
                             && s.StartDate <= today && s.EndDate >= today)
                    .Sum(s => (decimal?)s.Price) ?? 0m
            })
            .ToListAsync(ct);

        // Active users per gym in window.
        var setLogsByGym = await _db.WorkoutExerciseSetLogs.AsNoTracking()
            .Where(l => l.LoggedAt >= from && l.LoggedAt < to
                     && (!gymId.HasValue || l.GymId == gymId.Value))
            .GroupBy(l => l.GymId)
            .Select(g => new { GymId = g.Key, Users = g.Select(l => l.TraineeId).Distinct().Count() })
            .ToListAsync(ct);
        var usersByGym = setLogsByGym.ToDictionary(x => x.GymId, x => x.Users);

        // Per-gym revenue sparkline (last 30d).
        var sparkFrom = DateTime.UtcNow.AddDays(-30);
        var revenuePerGymPerDay = await _db.Payments.AsNoTracking()
            .Where(p => p.PaidAt >= sparkFrom
                     && (!gymId.HasValue || p.Subscription.GymId == gymId.Value))
            .GroupBy(p => new { p.Subscription.GymId, Day = DateOnly.FromDateTime(p.PaidAt.Date) })
            .Select(g => new { g.Key.GymId, g.Key.Day, Sum = g.Sum(p => p.Amount) })
            .ToListAsync(ct);
        var sparksByGym = revenuePerGymPerDay
            .GroupBy(x => x.GymId)
            .ToDictionary(g => g.Key, g => g.Select(x => new TimePointDto { Date = x.Day, Value = x.Sum }).OrderBy(p => p.Date).ToList());

        var topGymsByMrr = gymStats
            .OrderByDescending(g => g.Mrr)
            .Take(10)
            .Select(g => new TopGymRowDto
            {
                GymId = g.Id,
                Name = g.Name,
                ActiveSubscriptions = g.ActiveSubs,
                ActiveUsers = usersByGym.TryGetValue(g.Id, out var u) ? u : 0,
                Mrr = g.Mrr,
                Spark = sparksByGym.TryGetValue(g.Id, out var s) ? s : new List<TimePointDto>()
            })
            .ToList();

        var topGymsByUsers = gymStats
            .OrderByDescending(g => usersByGym.TryGetValue(g.Id, out var u) ? u : 0)
            .Take(10)
            .Select(g => new TopGymRowDto
            {
                GymId = g.Id,
                Name = g.Name,
                ActiveSubscriptions = g.ActiveSubs,
                ActiveUsers = usersByGym.TryGetValue(g.Id, out var u) ? u : 0,
                Mrr = g.Mrr,
                RetentionPct = g.ActiveSubs == 0 ? null
                    : (decimal?)Math.Round((usersByGym.TryGetValue(g.Id, out var au) ? au : 0) * 100.0 / g.ActiveSubs, 1)
            })
            .ToList();

        // Top exercises by usage in window.
        var setCountsByExercise = await _db.WorkoutExerciseSetLogs.AsNoTracking()
            .Where(l => l.LoggedAt >= from && l.LoggedAt < to
                     && (!gymId.HasValue || l.GymId == gymId.Value))
            .GroupBy(l => l.WorkoutExercise.ExerciseId)
            .Select(g => new { ExerciseId = g.Key, Count = g.Count() })
            .ToListAsync(ct);
        var setCountsMap = setCountsByExercise.ToDictionary(x => x.ExerciseId, x => x.Count);

        var topExercises = await _db.Exercises.AsNoTracking()
            .Select(e => new
            {
                e.Id,
                e.Name,
                e.TargetMuscle,
                LineCount = e.WorkoutExercises.Count
            })
            .OrderByDescending(e => e.LineCount)
            .Take(10)
            .ToListAsync(ct);

        var topExercisesDto = topExercises
            .Select(e => new TopExerciseRowDto
            {
                ExerciseId = e.Id,
                Name = e.Name,
                TargetMuscle = e.TargetMuscle,
                WorkoutLineCount = e.LineCount,
                LoggedSetsInWindow = setCountsMap.TryGetValue(e.Id, out var c) ? c : 0
            })
            .ToList();

        // Top coaches by active client count.
        var topCoaches = await _db.Coaches.AsNoTracking()
            .Where(c => !gymId.HasValue || c.GymId == gymId.Value)
            .Select(c => new TopCoachRowDto
            {
                CoachId = c.Id,
                Name = c.User.FullName,
                GymName = c.Gym.Name,
                ActiveClients = c.WorkoutPlans.Select(w => w.TraineeId).Distinct().Count(),
                WorkoutsAuthored = c.WorkoutPlans.Count(w => !w.IsTemplate)
            })
            .OrderByDescending(c => c.ActiveClients)
            .Take(10)
            .ToListAsync(ct);

        // Recent admin signups.
        var adminCutoff = DateTime.UtcNow.AddDays(-30);
        var recentAdmins = await _db.Users.AsNoTracking()
            .Where(u => u.Role == 2 && u.CreatedAt >= adminCutoff
                     && (!gymId.HasValue || u.GymId == gymId.Value))
            .OrderByDescending(u => u.CreatedAt)
            .Take(10)
            .Select(u => new RecentSignupRowDto
            {
                UserId = u.Id,
                Name = u.FullName,
                GymName = u.Gym.Name,
                CreatedAt = u.CreatedAt,
                EmailVerified = u.EmailVerifiedAt != null
            })
            .ToListAsync(ct);

        // Recent assessments.
        var recentAssessments = await _db.Assessments.AsNoTracking()
            .Where(a => !gymId.HasValue || a.User.GymId == gymId.Value)
            .OrderByDescending(a => a.CreatedAt)
            .Take(10)
            .Select(a => new RecentAssessmentRowDto
            {
                AssessmentId = a.Id,
                TraineeName = a.User.FullName,
                GymName = a.User.Gym.Name,
                FitnessGoal = a.FitnessGoal,
                WorkoutPlace = a.WorkoutPlace,
                CreatedAt = a.CreatedAt
            })
            .ToListAsync(ct);

        // Recent high-impact audit events.
        var auditCutoff = DateTime.UtcNow.AddDays(-30);
        var recentAudit = await _db.AuditLogs.AsNoTracking()
            .Where(a => a.CreatedAt >= auditCutoff
                     && (a.Action.StartsWith("User.Role")
                         || a.Action.StartsWith("Subscription.Cancel")
                         || a.Action.StartsWith("Gym.")
                         || a.Action.StartsWith("User.Lock"))
                     && (!gymId.HasValue || a.GymId == gymId.Value))
            .OrderByDescending(a => a.CreatedAt)
            .Take(20)
            .Select(a => new AuditEventRowDto
            {
                Id = a.Id,
                Action = a.Action,
                UserName = a.UserName,
                UserRole = a.UserRole,
                GymName = null,
                CreatedAt = a.CreatedAt
            })
            .ToListAsync(ct);

        // Composite Gym Health Score (0-100). Weighted blend, dropped to int.
        // MRR weight 40%, Active users 30%, Active subs 20%, Revenue growth 10%.
        var maxMrr   = gymStats.Count == 0 ? 1m : Math.Max(1m, gymStats.Max(g => g.Mrr));
        var maxUsers = usersByGym.Count == 0 ? 1 : Math.Max(1, usersByGym.Values.Max());
        var maxSubs  = gymStats.Count == 0 ? 1 : Math.Max(1, gymStats.Max(g => g.ActiveSubs));

        var prevMonthDate = today.AddMonths(-1);
        var prevMrrByGym = await _db.Subscriptions.AsNoTracking()
            .Where(s => s.Status == (int)SubscriptionStatusValue.Active
                     && s.StartDate <= prevMonthDate && s.EndDate >= prevMonthDate)
            .GroupBy(s => s.GymId)
            .Select(g => new { GymId = g.Key, Mrr = g.Sum(s => (decimal?)s.Price) ?? 0m })
            .ToListAsync(ct);
        var prevMrrMap = prevMrrByGym.ToDictionary(x => x.GymId, x => x.Mrr);

        var healthScores = gymStats
            .Select(g =>
            {
                var users = usersByGym.TryGetValue(g.Id, out var u) ? u : 0;
                var prevMrr = prevMrrMap.TryGetValue(g.Id, out var pm) ? pm : 0m;
                var growth  = prevMrr == 0 ? (g.Mrr > 0 ? 100m : 0m)
                                            : Math.Min(100m, Math.Max(-100m, (g.Mrr - prevMrr) * 100m / prevMrr));
                var score = (int)Math.Round(
                    (double)(g.Mrr / maxMrr) * 40
                  + (users / (double)maxUsers) * 30
                  + (g.ActiveSubs / (double)maxSubs) * 20
                  + ((double)((growth + 100m) / 200m)) * 10);
                return new GymHealthRowDto
                {
                    GymId = g.Id,
                    Name = g.Name,
                    Score = Math.Clamp(score, 0, 100),
                    Mrr = g.Mrr,
                    ActiveUsers = users,
                    ActiveSubscriptions = g.ActiveSubs,
                    RevenueGrowthPct = Math.Round(growth, 1)
                };
            })
            .OrderByDescending(g => g.Score)
            .Take(10)
            .ToList();

        return new LeaderboardsDto
        {
            TopGymsByMrr = topGymsByMrr,
            TopGymsByUsers = topGymsByUsers,
            TopExercises = topExercisesDto,
            TopCoaches = topCoaches,
            RecentAdmins = recentAdmins,
            RecentAssessments = recentAssessments,
            RecentAuditEvents = recentAudit,
            GymHealthScores = healthScores
        };
    }

    // -----------------------------------------------------------------
    // Zone 5: Segmentation donuts
    // -----------------------------------------------------------------

    public async Task<SegmentationDto> GetSegmentationAsync(ReportQuery query, CancellationToken ct = default)
    {
        var gymId = query.GymId;

        // User roles.
        var usersQ = _db.Users.AsNoTracking();
        if (gymId.HasValue) usersQ = usersQ.Where(u => u.GymId == gymId.Value);
        var roleCounts = await usersQ
            .GroupBy(u => u.Role)
            .Select(g => new { Role = g.Key, Count = g.Count() })
            .ToListAsync(ct);
        var roleSlices = roleCounts
            .Select(x => new SegmentSliceDto { Label = UserRole.ToName(x.Role), Count = x.Count })
            .ToList();

        // Subscription status.
        var subsQ = _db.Subscriptions.AsNoTracking();
        if (gymId.HasValue) subsQ = subsQ.Where(s => s.GymId == gymId.Value);
        var statusCounts = await subsQ
            .GroupBy(s => s.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(ct);
        var statusSlices = statusCounts
            .Select(x => new SegmentSliceDto
            {
                Label = ((SubscriptionStatusValue)x.Status).ToString(),
                Count = x.Count
            })
            .ToList();

        // Payment methods.
        var payQ = _db.Payments.AsNoTracking();
        if (gymId.HasValue) payQ = payQ.Where(p => p.Subscription.GymId == gymId.Value);
        var methodCounts = await payQ
            .GroupBy(p => p.PaymentMethod)
            .Select(g => new { Method = g.Key, Count = g.Count() })
            .ToListAsync(ct);
        var methodSlices = methodCounts
            .Select(x => new SegmentSliceDto
            {
                Label = ((PaymentMethodValue)x.Method).ToString(),
                Count = x.Count
            })
            .ToList();

        // Trainee goals.
        var traineesQ = _db.Trainees.AsNoTracking();
        if (gymId.HasValue) traineesQ = traineesQ.Where(t => t.GymId == gymId.Value);
        var goalCounts = await traineesQ
            .Where(t => t.Goal != null)
            .GroupBy(t => t.Goal)
            .Select(g => new { Goal = g.Key!, Count = g.Count() })
            .ToListAsync(ct);
        var goalSlices = goalCounts
            .OrderByDescending(x => x.Count)
            .Select(x => new SegmentSliceDto { Label = x.Goal, Count = x.Count })
            .ToList();

        // Experience levels.
        var assQ = _db.Assessments.AsNoTracking();
        if (gymId.HasValue) assQ = assQ.Where(a => a.User.GymId == gymId.Value);
        var experienceCounts = await assQ
            .Where(a => a.ExperienceLevel != null)
            .GroupBy(a => a.ExperienceLevel)
            .Select(g => new { Level = g.Key!, Count = g.Count() })
            .ToListAsync(ct);
        var experienceSlices = experienceCounts
            .OrderByDescending(x => x.Count)
            .Select(x => new SegmentSliceDto { Label = x.Level, Count = x.Count })
            .ToList();

        // Activity levels.
        var activityCounts = await assQ
            .GroupBy(a => a.ActivityLevel)
            .Select(g => new { Level = g.Key, Count = g.Count() })
            .ToListAsync(ct);
        var activitySlices = activityCounts
            .OrderByDescending(x => x.Count)
            .Select(x => new SegmentSliceDto { Label = x.Level, Count = x.Count })
            .ToList();

        return new SegmentationDto
        {
            UserRoles = roleSlices,
            SubscriptionStatus = statusSlices,
            PaymentMethods = methodSlices,
            TraineeGoals = goalSlices,
            ExperienceLevels = experienceSlices,
            ActivityLevels = activitySlices
        };
    }

    // -----------------------------------------------------------------
    // Zone 6: Engagement heatmap
    // -----------------------------------------------------------------

    public async Task<EngagementHeatmapDto> GetHeatmapAsync(ReportQuery query, CancellationToken ct = default)
    {
        var (from, to, _, _) = ResolveWindow(query);
        var gymId = query.GymId;

        // Pull just enough to bucketise client-side. Touching only LoggedAt + a
        // few keys keeps the payload tiny even for big windows.
        var setLogsQ = _db.WorkoutExerciseSetLogs.AsNoTracking()
            .Where(l => l.LoggedAt >= from && l.LoggedAt < to);
        if (gymId.HasValue) setLogsQ = setLogsQ.Where(l => l.GymId == gymId.Value);
        var workoutTimestamps = await setLogsQ.Select(l => l.LoggedAt).ToListAsync(ct);

        var attendQ = _db.Attendances.AsNoTracking()
            .Where(a => a.CheckInTime >= from && a.CheckInTime < to);
        if (gymId.HasValue) attendQ = attendQ.Where(a => a.GymId == gymId.Value);
        var attendanceTimestamps = await attendQ.Select(a => a.CheckInTime).ToListAsync(ct);

        var workouts = new int[7][];
        var attendance = new int[7][];
        for (var i = 0; i < 7; i++) { workouts[i] = new int[24]; attendance[i] = new int[24]; }

        foreach (var t in workoutTimestamps)
            workouts[(int)t.DayOfWeek][t.Hour]++;
        foreach (var t in attendanceTimestamps)
            attendance[(int)t.DayOfWeek][t.Hour]++;

        var wMax = 0; var aMax = 0;
        for (var d = 0; d < 7; d++)
        for (var h = 0; h < 24; h++)
        {
            if (workouts[d][h] > wMax)   wMax = workouts[d][h];
            if (attendance[d][h] > aMax) aMax = attendance[d][h];
        }

        return new EngagementHeatmapDto
        {
            Workouts = workouts,
            Attendance = attendance,
            WorkoutMax = wMax,
            AttendanceMax = aMax
        };
    }

    // -----------------------------------------------------------------
    // Zone 7: Security & AI
    // -----------------------------------------------------------------

    public async Task<SecurityAiDto> GetSecurityAiAsync(ReportQuery query, CancellationToken ct = default)
    {
        var (from, to, _, _) = ResolveWindow(query);
        var gymId = query.GymId;
        var now = DateTime.UtcNow;
        var yesterday = now.AddHours(-24);

        // Failed login spike — heuristic: users with FailedLoginCount > 0
        // and a recent lock event in the last 24h.
        var failedRecentQ = _db.Users.AsNoTracking()
            .Where(u => u.FailedLoginCount > 0
                     && u.LockoutUntil != null && u.LockoutUntil > yesterday);
        if (gymId.HasValue) failedRecentQ = failedRecentQ.Where(u => u.GymId == gymId.Value);
        var failedRecent = await failedRecentQ.CountAsync(ct);

        var lockedNowQ = _db.Users.AsNoTracking()
            .Where(u => u.LockoutUntil != null && u.LockoutUntil > now);
        if (gymId.HasValue) lockedNowQ = lockedNowQ.Where(u => u.GymId == gymId.Value);
        var lockedNow = await lockedNowQ.CountAsync(ct);

        // AI vs coach mealplan count in window.
        var mpQ = _db.MealPlans.AsNoTracking().Where(m => m.CreatedAt >= from && m.CreatedAt < to);
        if (gymId.HasValue) mpQ = mpQ.Where(m => m.GymId == gymId.Value);
        var aiCount    = await mpQ.CountAsync(m => m.IsAiGenerated, ct);
        var coachCount = await mpQ.CountAsync(m => !m.IsAiGenerated, ct);

        // Recent audit feed (last 50 of any action).
        var auditQ = _db.AuditLogs.AsNoTracking()
            .Where(a => !gymId.HasValue || a.GymId == gymId.Value);
        var recent = await auditQ
            .OrderByDescending(a => a.CreatedAt)
            .Take(50)
            .Select(a => new AuditEventRowDto
            {
                Id = a.Id,
                Action = a.Action,
                UserName = a.UserName,
                UserRole = a.UserRole,
                CreatedAt = a.CreatedAt
            })
            .ToListAsync(ct);

        return new SecurityAiDto
        {
            FailedLoginsLast24h = failedRecent,
            CurrentlyLockedAccounts = lockedNow,
            AiPlansInWindow = aiCount,
            CoachAuthoredPlansInWindow = coachCount,
            RecentEvents = recent
        };
    }

    // -----------------------------------------------------------------
    // Lookups
    // -----------------------------------------------------------------

    public Task<List<GymLookupRowDto>> GetGymLookupAsync(CancellationToken ct = default)
        => _db.Gyms.AsNoTracking()
            .Where(g => g.IsActive)
            .OrderBy(g => g.Name)
            .Select(g => new GymLookupRowDto { Id = g.Id, Name = g.Name })
            .ToListAsync(ct);
}
