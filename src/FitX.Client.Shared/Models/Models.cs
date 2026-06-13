using System.ComponentModel.DataAnnotations;

namespace FitX.Client.Models;

public class LoginRequest
{
    [Required] public string EmailOrPhone { get; set; } = string.Empty;
    [Required] public string Password { get; set; } = string.Empty;
}

public class RegisterRequest
{
    [Required] public string FullName { get; set; } = string.Empty;
    [Required] public string PhoneNumber { get; set; } = string.Empty;
    [EmailAddress] public string? Email { get; set; }
    [Required, MinLength(6)] public string Password { get; set; } = string.Empty;
    public string Role { get; set; } = "Trainee";
    public long GymId { get; set; }

    // Personal stats
    public int? Age { get; set; }
    public int? Height { get; set; }
    public int? Weight { get; set; }
    public string? Gender { get; set; }

    // Goals
    public string? Target { get; set; }
    public string? LevelOfExperience { get; set; }
}

public class AuthResponse
{
    public string AccessToken { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public UserInfo User { get; set; } = new();
}

public class ForgotPasswordResponseModel
{
    public bool Ok { get; set; }
    public string? DevToken { get; set; }
}

public class UserInfo
{
    public long Id { get; set; }
    public long GymId { get; set; }
    public string? GymName { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? ProfileImageUrl { get; set; }
    public string Role { get; set; } = "Trainee";
    public long? CoachId { get; set; }
    public long? TraineeId { get; set; }
    public bool IsActive { get; set; } = true;

    // Profile / fitness fields
    public int? Age { get; set; }
    public int? Height { get; set; }
    public int? Weight { get; set; }
    public string? Gender { get; set; }
    public string? Target { get; set; }
    public string? LevelOfExperience { get; set; }
    public DateTime? EmailVerifiedAt { get; set; }
}

public class PagedResult<T>
{
    public List<T> Items { get; set; } = new();
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
    public int TotalPages { get; set; }
    public bool HasNext { get; set; }
    public bool HasPrevious { get; set; }
}

public class WorkoutPlanModel
{
    public long Id { get; set; }
    public long GymId { get; set; }
    public long CoachId { get; set; }
    public string? CoachName { get; set; }
    public long TraineeId { get; set; }
    public string? TraineeName { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public bool IsTemplate { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<WorkoutDayModel> Days { get; set; } = new();
}

public class WorkoutDayModel
{
    public long Id { get; set; }
    public string DayName { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    public List<WorkoutExerciseModel> Exercises { get; set; } = new();
}

public class WorkoutExerciseListItemModel
{
    public long Id { get; set; }
    public long WorkoutDayId { get; set; }
    public string? DayName { get; set; }
    public long WorkoutPlanId { get; set; }
    public string? PlanTitle { get; set; }
    public long? GymId { get; set; }
    public string? GymName { get; set; }
    public long ExerciseId { get; set; }
    public string ExerciseName { get; set; } = string.Empty;
    public string? ExerciseImageUrl { get; set; }
    public int Sets { get; set; }
    public int Reps { get; set; }
    public decimal? Weight { get; set; }
    public int? RestSeconds { get; set; }
    public string? Notes { get; set; }
    public int SortOrder { get; set; }
    public List<SetTargetModel> SetTargets { get; set; } = new();
}

public class SetTargetModel
{
    public long Id { get; set; }
    public int SetNumber { get; set; }
    public int? TargetReps { get; set; }
    public decimal? TargetWeight { get; set; }
    public string? Notes { get; set; }
}

public class TraineeDayModel
{
    public long WorkoutDayId { get; set; }
    public string DayName { get; set; } = string.Empty;
    public string? PlanTitle { get; set; }
    public List<TraineeExerciseLineModel> Exercises { get; set; } = new();
}

public class TraineeExerciseLineModel
{
    public long Id { get; set; }
    public long ExerciseId { get; set; }
    public string ExerciseName { get; set; } = string.Empty;
    public string? ExerciseImageUrl { get; set; }
    public string? Notes { get; set; }
    public int? RestSeconds { get; set; }
    public int SortOrder { get; set; }
    public List<TraineeSetViewModel> Sets { get; set; } = new();
}

public class TraineeSetViewModel
{
    public int SetNumber { get; set; }
    public decimal? TargetWeight { get; set; }
    public int? TargetReps { get; set; }
    public decimal? PreviousWeight { get; set; }
    public int? PreviousReps { get; set; }
    public DateTime? PreviousLoggedAt { get; set; }
    public decimal? ActualWeight { get; set; }
    public int? ActualReps { get; set; }
    public bool Completed { get; set; }
}

public class SetLogResultModel
{
    public long Id { get; set; }
    public long WorkoutExerciseId { get; set; }
    public int SetNumber { get; set; }
    public int? ActualReps { get; set; }
    public decimal? ActualWeight { get; set; }
    public bool Completed { get; set; }
    public DateTime LoggedAt { get; set; }
}

// Workout history (Stage 20)
public class WorkoutSessionHistoryModel
{
    public DateOnly Date { get; set; }
    public int TotalSets { get; set; }
    public int CompletedSets { get; set; }
    public decimal TotalVolume { get; set; }
    public List<WorkoutExerciseHistoryModel> Exercises { get; set; } = new();
}

public class WorkoutExerciseHistoryModel
{
    public long ExerciseId { get; set; }
    public string ExerciseName { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public int SetsCompleted { get; set; }
    public decimal? HeaviestWeight { get; set; }
    public int? BestReps { get; set; }
    public decimal Volume { get; set; }
    public List<SetHistoryModel> Sets { get; set; } = new();
}

public class SetHistoryModel
{
    public int SetNumber { get; set; }
    public int? ActualReps { get; set; }
    public decimal? ActualWeight { get; set; }
    public bool Completed { get; set; }
}

// ================================================================
// SuperAdmin Smart Reports (CEO dashboard) — wire-format mirrors of
// FitX.Application.DTOs.Reports.*
// ================================================================

public class TimePointModel
{
    public DateOnly Date { get; set; }
    public decimal Value { get; set; }
}

public class KpiTileModel
{
    public string Key { get; set; } = "";
    public string Label { get; set; } = "";
    public decimal Value { get; set; }
    public decimal? PreviousValue { get; set; }
    public string Unit { get; set; } = "";
    public string Format { get; set; } = "count";
    public List<TimePointModel> Spark { get; set; } = new();

    /// <summary>Percent change vs previous period, null if previous is 0 or absent.</summary>
    public decimal? DeltaPct
    {
        get
        {
            if (PreviousValue is null || PreviousValue == 0) return null;
            return Math.Round((Value - PreviousValue.Value) * 100m / Math.Abs(PreviousValue.Value), 1);
        }
    }
}

public class KpiOverviewModel
{
    public KpiTileModel Mrr { get; set; } = new();
    public KpiTileModel ActiveGyms { get; set; } = new();
    public KpiTileModel ActiveUsers { get; set; } = new();
    public KpiTileModel NetTraineeGrowth { get; set; } = new();
    public KpiTileModel WorkoutSessions { get; set; } = new();
    public KpiTileModel AvgSubscriptionValue { get; set; } = new();
}

public class HealthMonitorsModel
{
    public ExpiringSubscriptionsModel ExpiringSoon { get; set; } = new();
    public int ChurnRiskGyms { get; set; }
    public ContactBacklogModel ContactBacklog { get; set; } = new();
    public int LockedAccounts { get; set; }
    public int StaleExpiredSubs { get; set; }
    public int UnverifiedEmails { get; set; }
    public int PendingUsers { get; set; }
    public int PendingSubscriptions { get; set; }
}

public class ExpiringSubscriptionsModel
{
    public int Count { get; set; }
    public decimal AtRiskRevenue { get; set; }
    public List<ExpiringSubRowModel> Top { get; set; } = new();
}

public class ExpiringSubRowModel
{
    public long SubscriptionId { get; set; }
    public string TraineeName { get; set; } = "";
    public string GymName { get; set; } = "";
    public DateOnly EndDate { get; set; }
    public decimal? Price { get; set; }
    public string Currency { get; set; } = "USD";
}

public class ContactBacklogModel
{
    public int Open { get; set; }
    public int OldestDays { get; set; }
}

public class TrendsModel
{
    public List<TimePointModel> Revenue { get; set; } = new();
    public UserGrowthSeriesModel UserGrowth { get; set; } = new();
    public List<TimePointModel> WorkoutSessions { get; set; } = new();
    public MealPlanAdoptionSeriesModel MealPlanAdoption { get; set; } = new();
    public List<TimePointModel> Attendance { get; set; } = new();
    public List<TimePointModel> Assessments { get; set; } = new();
    public List<TimePointModel> VolumeLifted { get; set; } = new();
}

public class UserGrowthSeriesModel
{
    public List<TimePointModel> Trainees { get; set; } = new();
    public List<TimePointModel> Coaches { get; set; } = new();
    public List<TimePointModel> Admins { get; set; } = new();
}

public class MealPlanAdoptionSeriesModel
{
    public List<TimePointModel> Ai { get; set; } = new();
    public List<TimePointModel> Coach { get; set; } = new();
}

public class LeaderboardsModel
{
    public List<TopGymRowModel> TopGymsByMrr { get; set; } = new();
    public List<TopGymRowModel> TopGymsByUsers { get; set; } = new();
    public List<TopExerciseRowModel> TopExercises { get; set; } = new();
    public List<TopCoachRowModel> TopCoaches { get; set; } = new();
    public List<RecentSignupRowModel> RecentAdmins { get; set; } = new();
    public List<RecentAssessmentRowModel> RecentAssessments { get; set; } = new();
    public List<AuditEventRowModel> RecentAuditEvents { get; set; } = new();
    public List<GymHealthRowModel> GymHealthScores { get; set; } = new();
}

public class TopGymRowModel
{
    public long GymId { get; set; }
    public string Name { get; set; } = "";
    public int ActiveSubscriptions { get; set; }
    public int ActiveUsers { get; set; }
    public decimal Mrr { get; set; }
    public decimal? RetentionPct { get; set; }
    public List<TimePointModel> Spark { get; set; } = new();
}

public class TopExerciseRowModel
{
    public long ExerciseId { get; set; }
    public string Name { get; set; } = "";
    public string? TargetMuscle { get; set; }
    public int WorkoutLineCount { get; set; }
    public int LoggedSetsInWindow { get; set; }
}

public class TopCoachRowModel
{
    public long CoachId { get; set; }
    public string Name { get; set; } = "";
    public string GymName { get; set; } = "";
    public int ActiveClients { get; set; }
    public int WorkoutsAuthored { get; set; }
}

public class RecentSignupRowModel
{
    public long UserId { get; set; }
    public string Name { get; set; } = "";
    public string GymName { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public bool EmailVerified { get; set; }
}

public class RecentAssessmentRowModel
{
    public long AssessmentId { get; set; }
    public string TraineeName { get; set; } = "";
    public string GymName { get; set; } = "";
    public string? FitnessGoal { get; set; }
    public string? WorkoutPlace { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AuditEventRowModel
{
    public long Id { get; set; }
    public string Action { get; set; } = "";
    public string? UserName { get; set; }
    public string? UserRole { get; set; }
    public string? GymName { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class GymHealthRowModel
{
    public long GymId { get; set; }
    public string Name { get; set; } = "";
    public int Score { get; set; }
    public decimal Mrr { get; set; }
    public int ActiveUsers { get; set; }
    public int ActiveSubscriptions { get; set; }
    public decimal RevenueGrowthPct { get; set; }
}

public class SegmentationModel
{
    public List<SegmentSliceModel> UserRoles { get; set; } = new();
    public List<SegmentSliceModel> SubscriptionStatus { get; set; } = new();
    public List<SegmentSliceModel> PaymentMethods { get; set; } = new();
    public List<SegmentSliceModel> TraineeGoals { get; set; } = new();
    public List<SegmentSliceModel> ExperienceLevels { get; set; } = new();
    public List<SegmentSliceModel> ActivityLevels { get; set; } = new();
}

public class SegmentSliceModel
{
    public string Label { get; set; } = "";
    public int Count { get; set; }
}

public class EngagementHeatmapModel
{
    public int[][] Workouts { get; set; } = Empty7x24();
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

public class SecurityAiModel
{
    public int FailedLoginsLast24h { get; set; }
    public int CurrentlyLockedAccounts { get; set; }
    public int AiPlansInWindow { get; set; }
    public int CoachAuthoredPlansInWindow { get; set; }
    public List<AuditEventRowModel> RecentEvents { get; set; } = new();
}

public class ReportWindowModel
{
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public DateTime ComparePreviousFrom { get; set; }
    public DateTime ComparePreviousTo { get; set; }
    public long? GymId { get; set; }
    public DateTime GeneratedAt { get; set; }
}

public class ReportsBundleModel
{
    public ReportWindowModel Window { get; set; } = new();
    public KpiOverviewModel Kpis { get; set; } = new();
    public HealthMonitorsModel Health { get; set; } = new();
    public TrendsModel Trends { get; set; } = new();
    public LeaderboardsModel Leaderboards { get; set; } = new();
    public SegmentationModel Segmentation { get; set; } = new();
    public EngagementHeatmapModel Heatmap { get; set; } = new();
    public SecurityAiModel Security { get; set; } = new();
}

public class GymLookupRowModel
{
    public long Id { get; set; }
    public string Name { get; set; } = "";
}

public class WorkoutDayListItemModel
{
    public long Id { get; set; }
    public long WorkoutPlanId { get; set; }
    public string? PlanTitle { get; set; }
    public long? GymId { get; set; }
    public string? GymName { get; set; }
    public string DayName { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    public int ExerciseCount { get; set; }
}

public class WorkoutExerciseModel
{
    public long Id { get; set; }
    public long ExerciseId { get; set; }
    public string ExerciseName { get; set; } = string.Empty;
    public string? ExerciseImageUrl { get; set; }
    public int Sets { get; set; }
    public int Reps { get; set; }
    public decimal? Weight { get; set; }
    public int? RestSeconds { get; set; }
    public string? Notes { get; set; }
    public int SortOrder { get; set; }
}

public class ExerciseModel
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? TargetMuscle { get; set; }
    /// <summary>Free-text difficulty label (e.g. "Beginner", "Intermediate", "Advanced").</summary>
    public string? DifficultyLevel { get; set; }
    public string? VideoUrl { get; set; }
    public string? ImageUrl { get; set; }
    public DateTime CreatedAt { get; set; }

    // FitDb 2026-05-14 additions
    public string? ArabicName { get; set; }
    public string? Equipment { get; set; }
    public string? SetsCount { get; set; }
    public string? Reps { get; set; }
    public string? RestTime { get; set; }
    public int? CaloriesBurned { get; set; }
    public string? ExerciseType { get; set; }
    public bool? IsFeatured { get; set; }
    public bool? IsActive { get; set; }

    public List<ExerciseStepModel> Steps { get; set; } = new();
    public List<ExerciseBenefitModel> Benefits { get; set; } = new();
    public List<ExerciseMistakeModel> Mistakes { get; set; } = new();
}

public class ExerciseStepModel
{
    public long Id { get; set; }
    public int? StepNumber { get; set; }
    public string? Description { get; set; }
}

public class ExerciseBenefitModel
{
    public long Id { get; set; }
    public string? Benefit { get; set; }
}

public class ExerciseMistakeModel
{
    public long Id { get; set; }
    public string? Mistake { get; set; }
}

public class ProgressLogModel
{
    public long Id { get; set; }
    public long TraineeId { get; set; }
    public decimal? Weight { get; set; }
    public decimal? BodyFatPercentage { get; set; }
    public decimal? Chest { get; set; }
    public decimal? Waist { get; set; }
    public decimal? Arm { get; set; }
    public string? Notes { get; set; }
    public DateTime LoggedAt { get; set; }
}

public class SubscriptionModel
{
    public long Id { get; set; }
    public long GymId { get; set; }
    public string? GymName { get; set; }
    public long TraineeId { get; set; }
    public string? TraineeName { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public decimal? Price { get; set; }
    public int Status { get; set; }
    public string StatusName => Status switch
    {
        0 => "Pending",
        1 => "Active",
        2 => "Expired",
        3 => "Cancelled",
        _ => "Unknown"
    };
}

public class NotificationModel
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public string? Title { get; set; }
    public string? Body { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class NotificationListResponseModel
{
    public List<NotificationModel> Items { get; set; } = new();
    public int UnreadCount { get; set; }
}

public class ContactUs
{
    public long Id { get; set; }
    public long? GymId { get; set; }
    public string? GymName { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Subject { get; set; }
    public string Message { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public bool IsHandled { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? HandledAt { get; set; }
    public string? HandledByName { get; set; }
}

public class ManagedUserModel
{
    public long Id { get; set; }
    public long GymId { get; set; }
    public string? GymName { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? ProfileImageUrl { get; set; }
    public string Role { get; set; } = "Trainee";
    public int RoleValue { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public long? CoachId { get; set; }
    public long? TraineeId { get; set; }
}

public class GymLookupModel
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? LogoUrl { get; set; }
}

public class GymModel
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string? Address { get; set; }
    public string? LogoUrl { get; set; }
    /// <summary>Inline (base64 / text) logo storage exposed by the API.</summary>
    public string? Logo { get; set; }
    public bool IsActive { get; set; }
    public int? CountUsers { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public int TotalUsers { get; set; }
    public int ActiveSubscriptions { get; set; }
}

public class AssessmentModel
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public string? UserFullName { get; set; }
    public string? UserPhone { get; set; }
    public string? UserEmail { get; set; }
    public long? GymId { get; set; }
    public string? GymName { get; set; }

    public int WorkoutDaysPerWeek { get; set; }
    public string WorkoutPlace { get; set; } = string.Empty;
    public bool HasEquipment { get; set; }
    public string? EquipmentDetails { get; set; }
    public bool HasInjuries { get; set; }
    public string? InjuryDetails { get; set; }
    public string? DietType { get; set; }
    public decimal? SleepHours { get; set; }
    public string ActivityLevel { get; set; } = string.Empty;
    public string? FitnessGoal { get; set; }
    public string? ExperienceLevel { get; set; }
    public decimal? CurrentWeight { get; set; }
    public decimal? TargetWeight { get; set; }
    public decimal? Height { get; set; }
    public int? Age { get; set; }
    public string? Gender { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class MealPlanModel
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public string? UserFullName { get; set; }
    public long GymId { get; set; }
    public string? GymName { get; set; }
    public long? AssessmentId { get; set; }
    public string PlanName { get; set; } = string.Empty;
    public string Goal { get; set; } = string.Empty;
    public int DailyCalories { get; set; }
    public decimal? ProteinGrams { get; set; }
    public decimal? CarbsGrams { get; set; }
    public decimal? FatGrams { get; set; }
    public decimal? WaterLiters { get; set; }
    public string? Notes { get; set; }
    public bool IsAiGenerated { get; set; }
    public bool IsActive { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public List<MealModel> Meals { get; set; } = new();
}

public class MealModel
{
    public long Id { get; set; }
    public string MealType { get; set; } = string.Empty;
    public string MealName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int Calories { get; set; }
    public decimal? Protein { get; set; }
    public decimal? Carbs { get; set; }
    public decimal? Fat { get; set; }
    public TimeOnly? MealTime { get; set; }
    public string? ImageUrl { get; set; }
    public bool IsRecommended { get; set; }
    public int SortOrder { get; set; }
    public List<MealItemModel> Items { get; set; } = new();
}

public class MealItemModel
{
    public long Id { get; set; }
    public string FoodName { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public string Unit { get; set; } = string.Empty;
    public int? Calories { get; set; }
    public decimal? Protein { get; set; }
    public decimal? Carbs { get; set; }
    public decimal? Fat { get; set; }
}

public class MealPlanListItemModel
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public string? UserFullName { get; set; }
    public long GymId { get; set; }
    public string? GymName { get; set; }
    public string PlanName { get; set; } = string.Empty;
    public string Goal { get; set; } = string.Empty;
    public int DailyCalories { get; set; }
    public bool IsAiGenerated { get; set; }
    public bool IsActive { get; set; }
    public int MealCount { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class DailyTrackingModel
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public long? MealPlanId { get; set; }
    public DateOnly TrackingDate { get; set; }
    public int? TotalCalories { get; set; }
    public decimal? TotalProtein { get; set; }
    public decimal? TotalCarbs { get; set; }
    public decimal? TotalFat { get; set; }
    public decimal? WaterIntakeLiters { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class WorkoutGenerationResultModel
{
    public long WorkoutPlanId { get; set; }
    public string Title { get; set; } = string.Empty;
    public int DaysCount { get; set; }
    public int TotalExercises { get; set; }
}

public class NutritionTargetsModel
{
    public int Bmr { get; set; }
    public int TdeeCalories { get; set; }
    public decimal ProteinGrams { get; set; }
    public decimal CarbsGrams { get; set; }
    public decimal FatGrams { get; set; }
    public decimal WaterLiters { get; set; }
    public string ActivityLevel { get; set; } = "Medium";
    public double ActivityFactor { get; set; } = 1.55;
    public string Goal { get; set; } = "Maintain";
}

public class NutritionGenerationResultModel
{
    public long MealPlanId { get; set; }
    public NutritionTargetsModel Targets { get; set; } = new();
}

public class AssessmentPrefillModel
{
    public bool HasExistingAssessment { get; set; }
    public long? ExistingAssessmentId { get; set; }
    public int? Age { get; set; }
    public decimal? Height { get; set; }
    public decimal? CurrentWeight { get; set; }
    public decimal? TargetWeight { get; set; }
    public string? Gender { get; set; }
    public string? FitnessGoal { get; set; }
    public string? ExperienceLevel { get; set; }
    public int? WorkoutDaysPerWeek { get; set; }
    public string? WorkoutPlace { get; set; }
    public bool? HasEquipment { get; set; }
    public string? EquipmentDetails { get; set; }
    public bool? HasInjuries { get; set; }
    public string? InjuryDetails { get; set; }
    public string? DietType { get; set; }
    public decimal? SleepHours { get; set; }
    public string? ActivityLevel { get; set; }
    public string? Notes { get; set; }
}
