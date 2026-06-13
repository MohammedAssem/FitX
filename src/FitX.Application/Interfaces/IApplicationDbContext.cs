using FitX.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FitX.Application.Interfaces;

public interface IApplicationDbContext
{
    DbSet<Users> Users { get; }
    DbSet<Gym> Gyms { get; }
    DbSet<Coach> Coaches { get; }
    DbSet<Trainee> Trainees { get; }
    DbSet<Exercise> Exercises { get; }
    DbSet<ExerciseStep> ExerciseSteps { get; }
    DbSet<ExerciseBenefit> ExerciseBenefits { get; }
    DbSet<ExerciseMistake> ExerciseMistakes { get; }
    DbSet<WorkoutPlan> WorkoutPlans { get; }
    DbSet<WorkoutExerciseSet> WorkoutExerciseSets { get; }
    DbSet<WorkoutExerciseSetLog> WorkoutExerciseSetLogs { get; }
    DbSet<WorkoutDay> WorkoutDays { get; }
    DbSet<WorkoutExercise> WorkoutExercises { get; }
    DbSet<ExerciseLog> ExerciseLogs { get; }
    DbSet<ProgressLog> ProgressLogs { get; }
    DbSet<DietPlan> DietPlans { get; }
    DbSet<DietMeal> DietMeals { get; }
    DbSet<Subscription> Subscriptions { get; }
    DbSet<Payment> Payments { get; }
    DbSet<Attendance> Attendances { get; }
    DbSet<Notification> Notifications { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    DbSet<PasswordResetToken> PasswordResetTokens { get; }
    DbSet<ContactUs> ContactUs { get; }
    DbSet<Assessment> Assessments { get; }
    DbSet<MealPlan> MealPlans { get; }
    DbSet<Meal> Meals { get; }
    DbSet<MealItem> MealItems { get; }
    DbSet<DailyNutritionTracking> DailyNutritionTracking { get; }
    DbSet<AuditLog> AuditLogs { get; }
    DbSet<EmailVerificationToken> EmailVerificationTokens { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
