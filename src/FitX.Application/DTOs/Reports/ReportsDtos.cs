namespace FitX.Application.DTOs.Reports;

// =====================================================================
// FitX Smart Reports — DTO surface for the SuperAdmin dashboard.
//
// All shapes here are READ-ONLY projections optimised for the
// /superadmin/reports page. They are intentionally flat and JSON-stable
// so per-card CSV export is a one-liner on the client.
// =====================================================================

/// <summary>
/// Inputs every report endpoint accepts: window, optional gym filter, and
/// the "compare vs previous period" toggle (off by default for speed).
/// </summary>
public class ReportQuery
{
    /// <summary>UTC start (inclusive). Defaults to "now − 30 days" on the server.</summary>
    public DateTime? From { get; set; }
    /// <summary>UTC end (exclusive). Defaults to "now" on the server.</summary>
    public DateTime? To { get; set; }
    /// <summary>Optional drill-down to a single gym.</summary>
    public long? GymId { get; set; }
    /// <summary>If true, the server also returns the matching prior-period values for delta math.</summary>
    public bool Compare { get; set; }
}

/// <summary>
/// A single timestamped value used to render sparklines, area charts, and
/// bar charts. Date is always the UTC day at midnight.
/// </summary>
public class TimePointDto
{
    public DateOnly Date { get; set; }
    public decimal Value { get; set; }
}

/// <summary>
/// One KPI tile on the hero strip — the value, its prior-period equivalent
/// (so the client can compute Δ% safely without re-querying), the unit, and
/// a 30-day sparkline.
/// </summary>
public class KpiTileDto
{
    public string Key { get; set; } = "";
    public string Label { get; set; } = "";
    public decimal Value { get; set; }
    public decimal? PreviousValue { get; set; }
    public string Unit { get; set; } = "";
    /// <summary>One of: "money", "count", "percent". Drives client formatting.</summary>
    public string Format { get; set; } = "count";
    public List<TimePointDto> Spark { get; set; } = new();
}

/// <summary>Zone 1: every KPI tile in one request.</summary>
public class KpiOverviewDto
{
    public KpiTileDto Mrr { get; set; } = new();
    public KpiTileDto ActiveGyms { get; set; } = new();
    public KpiTileDto ActiveUsers { get; set; } = new();
    public KpiTileDto NetTraineeGrowth { get; set; } = new();
    public KpiTileDto WorkoutSessions { get; set; } = new();
    public KpiTileDto AvgSubscriptionValue { get; set; } = new();
}

// ---------- Zone 2: Health monitors ----------

public class HealthMonitorsDto
{
    public ExpiringSubscriptionsDto ExpiringSoon { get; set; } = new();
    public int ChurnRiskGyms { get; set; }
    public ContactBacklogDto ContactBacklog { get; set; } = new();
    public int LockedAccounts { get; set; }
    public int StaleExpiredSubs { get; set; }
    public int UnverifiedEmails { get; set; }
    public int PendingUsers { get; set; }
    public int PendingSubscriptions { get; set; }
}

public class ExpiringSubscriptionsDto
{
    public int Count { get; set; }
    public decimal AtRiskRevenue { get; set; }
    public List<ExpiringSubRowDto> Top { get; set; } = new();
}

public class ExpiringSubRowDto
{
    public long SubscriptionId { get; set; }
    public string TraineeName { get; set; } = "";
    public string GymName { get; set; } = "";
    public DateOnly EndDate { get; set; }
    public decimal? Price { get; set; }
    public string Currency { get; set; } = "USD";
}

public class ContactBacklogDto
{
    public int Open { get; set; }
    public int OldestDays { get; set; }
}

// ---------- Zone 3: Trends ----------

public class TrendsDto
{
    public List<TimePointDto> Revenue { get; set; } = new();
    public UserGrowthSeriesDto UserGrowth { get; set; } = new();
    public List<TimePointDto> WorkoutSessions { get; set; } = new();
    public MealPlanAdoptionSeriesDto MealPlanAdoption { get; set; } = new();
    public List<TimePointDto> Attendance { get; set; } = new();
    public List<TimePointDto> Assessments { get; set; } = new();
    public List<TimePointDto> VolumeLifted { get; set; } = new();
}

public class UserGrowthSeriesDto
{
    public List<TimePointDto> Trainees { get; set; } = new();
    public List<TimePointDto> Coaches { get; set; } = new();
    public List<TimePointDto> Admins { get; set; } = new();
}

public class MealPlanAdoptionSeriesDto
{
    public List<TimePointDto> Ai { get; set; } = new();
    public List<TimePointDto> Coach { get; set; } = new();
}

// ---------- Zone 4: Operational leaderboards ----------

public class LeaderboardsDto
{
    public List<TopGymRowDto> TopGymsByMrr { get; set; } = new();
    public List<TopGymRowDto> TopGymsByUsers { get; set; } = new();
    public List<TopExerciseRowDto> TopExercises { get; set; } = new();
    public List<TopCoachRowDto> TopCoaches { get; set; } = new();
    public List<RecentSignupRowDto> RecentAdmins { get; set; } = new();
    public List<RecentAssessmentRowDto> RecentAssessments { get; set; } = new();
    public List<AuditEventRowDto> RecentAuditEvents { get; set; } = new();
    public List<GymHealthRowDto> GymHealthScores { get; set; } = new();
}

public class TopGymRowDto
{
    public long GymId { get; set; }
    public string Name { get; set; } = "";
    public int ActiveSubscriptions { get; set; }
    public int ActiveUsers { get; set; }
    public decimal Mrr { get; set; }
    public decimal? RetentionPct { get; set; }
    public List<TimePointDto> Spark { get; set; } = new();
}

public class TopExerciseRowDto
{
    public long ExerciseId { get; set; }
    public string Name { get; set; } = "";
    public string? TargetMuscle { get; set; }
    public int WorkoutLineCount { get; set; }
    public int LoggedSetsInWindow { get; set; }
}

public class TopCoachRowDto
{
    public long CoachId { get; set; }
    public string Name { get; set; } = "";
    public string GymName { get; set; } = "";
    public int ActiveClients { get; set; }
    public int WorkoutsAuthored { get; set; }
}

public class RecentSignupRowDto
{
    public long UserId { get; set; }
    public string Name { get; set; } = "";
    public string GymName { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public bool EmailVerified { get; set; }
}

public class RecentAssessmentRowDto
{
    public long AssessmentId { get; set; }
    public string TraineeName { get; set; } = "";
    public string GymName { get; set; } = "";
    public string? FitnessGoal { get; set; }
    public string? WorkoutPlace { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AuditEventRowDto
{
    public long Id { get; set; }
    public string Action { get; set; } = "";
    public string? UserName { get; set; }
    public string? UserRole { get; set; }
    public string? GymName { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Composite gym ranking — Health Score = weighted mix of MRR, growth,
/// engagement, and inverse-churn (all normalised to 0–100).
/// </summary>
public class GymHealthRowDto
{
    public long GymId { get; set; }
    public string Name { get; set; } = "";
    public int Score { get; set; }
    public decimal Mrr { get; set; }
    public int ActiveUsers { get; set; }
    public int ActiveSubscriptions { get; set; }
    public decimal RevenueGrowthPct { get; set; }
}

// ---------- Zone 5: Segmentation donuts ----------

public class SegmentationDto
{
    public List<SegmentSliceDto> UserRoles { get; set; } = new();
    public List<SegmentSliceDto> SubscriptionStatus { get; set; } = new();
    public List<SegmentSliceDto> PaymentMethods { get; set; } = new();
    public List<SegmentSliceDto> TraineeGoals { get; set; } = new();
    public List<SegmentSliceDto> ExperienceLevels { get; set; } = new();
    public List<SegmentSliceDto> ActivityLevels { get; set; } = new();
}

public class SegmentSliceDto
{
    public string Label { get; set; } = "";
    public int Count { get; set; }
}

// ---------- Zone 6: Engagement heatmap ----------

/// <summary>
/// A 7×24 matrix (day-of-week × hour-of-day) of activity counts.
/// Rendered as a SVG heatmap so the exec can spot peak training times at a glance.
/// </summary>
public class EngagementHeatmapDto
{
    /// <summary>Workout-session counts. Index: [dayOfWeek 0-6 (Sun=0)][hour 0-23].</summary>
    public int[][] Workouts { get; set; } = Empty7x24();
    /// <summary>Attendance check-in counts, same shape.</summary>
    public int[][] Attendance { get; set; } = Empty7x24();
    public int WorkoutMax { get; set; }
    public int AttendanceMax { get; set; }

    private static int[][] Empty7x24()
    {
        var m = new int[7][];
        for (var i = 0; i < 7; i++) m[i] = new int[24];
        return m;
    }
}

// ---------- Zone 7: Security & AI ----------

public class SecurityAiDto
{
    public int FailedLoginsLast24h { get; set; }
    public int CurrentlyLockedAccounts { get; set; }
    public int AiPlansInWindow { get; set; }
    public int CoachAuthoredPlansInWindow { get; set; }
    public List<AuditEventRowDto> RecentEvents { get; set; } = new();
}

// ---------- One-shot bundle (used by the page on first load) ----------

/// <summary>
/// Single round-trip payload the page hydrates on initial load. Subsequent
/// filter changes call the individual section endpoints to keep responses small.
/// </summary>
public class ReportsBundleDto
{
    public ReportWindowDto Window { get; set; } = new();
    public KpiOverviewDto Kpis { get; set; } = new();
    public HealthMonitorsDto Health { get; set; } = new();
    public TrendsDto Trends { get; set; } = new();
    public LeaderboardsDto Leaderboards { get; set; } = new();
    public SegmentationDto Segmentation { get; set; } = new();
    public EngagementHeatmapDto Heatmap { get; set; } = new();
    public SecurityAiDto Security { get; set; } = new();
}

public class ReportWindowDto
{
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public DateTime ComparePreviousFrom { get; set; }
    public DateTime ComparePreviousTo { get; set; }
    public long? GymId { get; set; }
    public DateTime GeneratedAt { get; set; }
}

/// <summary>Lookup list used by the global gym filter dropdown.</summary>
public class GymLookupRowDto
{
    public long Id { get; set; }
    public string Name { get; set; } = "";
}
