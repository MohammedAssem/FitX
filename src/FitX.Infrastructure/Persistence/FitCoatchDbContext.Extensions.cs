using FitX.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FitX.Infrastructure.Persistence;

public partial class FitCoatchDbContext
{
    public virtual DbSet<RefreshToken> RefreshTokens { get; set; } = null!;
    public virtual DbSet<ContactUs> ContactUs { get; set; } = null!;
    public virtual DbSet<PasswordResetToken> PasswordResetTokens { get; set; } = null!;
    public virtual DbSet<WorkoutExerciseSet> WorkoutExerciseSets { get; set; } = null!;
    public virtual DbSet<WorkoutExerciseSetLog> WorkoutExerciseSetLogs { get; set; } = null!;
    public virtual DbSet<Assessment> Assessments { get; set; } = null!;
    public virtual DbSet<MealPlan> MealPlans { get; set; } = null!;
    public virtual DbSet<Meal> Meals { get; set; } = null!;
    public virtual DbSet<MealItem> MealItems { get; set; } = null!;
    public virtual DbSet<DailyNutritionTracking> DailyNutritionTracking { get; set; } = null!;
    public virtual DbSet<AuditLog> AuditLogs { get; set; } = null!;
    public virtual DbSet<EmailVerificationToken> EmailVerificationTokens { get; set; } = null!;

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.ToTable("RefreshTokens");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Token).HasMaxLength(500).IsRequired();
            entity.Property(e => e.ReplacedByToken).HasMaxLength(500);
            entity.Property(e => e.CreatedByIp).HasMaxLength(64);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())").HasColumnType("datetime");
            entity.Property(e => e.ExpiresAt).HasColumnType("datetime");
            entity.Property(e => e.RevokedAt).HasColumnType("datetime");
            entity.HasIndex(e => e.Token).IsUnique();
            entity.HasIndex(e => e.UserId);

            entity.HasOne(e => e.User)
                  .WithMany()
                  .HasForeignKey(e => e.UserId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ContactUs>(entity =>
        {
            entity.ToTable("ContactUs");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.FullName).HasMaxLength(150).IsRequired();
            entity.Property(e => e.GymName).HasMaxLength(150);
            entity.Property(e => e.Email).HasMaxLength(150);
            entity.Property(e => e.PhoneNumber).HasMaxLength(40);
            entity.Property(e => e.Subject).HasMaxLength(200);
            entity.Property(e => e.Message).IsRequired();
            entity.Property(e => e.HandledByName).HasMaxLength(150);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())").HasColumnType("datetime");
            entity.Property(e => e.HandledAt).HasColumnType("datetime");
            entity.Property(e => e.IsRead).HasDefaultValue(false);
            entity.Property(e => e.IsHandled).HasDefaultValue(false);

            entity.HasIndex(e => e.CreatedAt);
            entity.HasIndex(e => e.GymId);
            entity.HasIndex(e => e.Email);
            entity.HasIndex(e => new { e.IsRead, e.IsHandled });
        });

        modelBuilder.Entity<PasswordResetToken>(entity =>
        {
            entity.ToTable("PasswordResetTokens");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Token).HasMaxLength(200).IsRequired();
            entity.Property(e => e.RequestIp).HasMaxLength(64);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())").HasColumnType("datetime");
            entity.Property(e => e.ExpiresAt).HasColumnType("datetime");
            entity.Property(e => e.UsedAt).HasColumnType("datetime");
            entity.HasIndex(e => e.Token).IsUnique();
            entity.HasIndex(e => e.UserId);

            entity.HasOne(e => e.User)
                  .WithMany()
                  .HasForeignKey(e => e.UserId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<WorkoutExerciseSet>(entity =>
        {
            entity.ToTable("WorkoutExerciseSets");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.TargetWeight).HasColumnType("decimal(10, 2)");
            entity.Property(e => e.Notes).HasMaxLength(500);
            entity.HasIndex(e => e.WorkoutExerciseId);
            entity.HasIndex(e => new { e.WorkoutExerciseId, e.SetNumber }).IsUnique();
            entity.HasOne(e => e.WorkoutExercise).WithMany(p => p.SetTargets)
                .HasForeignKey(e => e.WorkoutExerciseId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_WorkoutExerciseSets_WorkoutExercises");
        });

        modelBuilder.Entity<Assessment>(entity =>
        {
            entity.ToTable("Assessments");
            entity.HasKey(e => e.Id);

            entity.Property(e => e.WorkoutPlace).HasMaxLength(100).IsRequired();
            entity.Property(e => e.EquipmentDetails).HasMaxLength(1000);
            entity.Property(e => e.InjuryDetails).HasMaxLength(1000);
            entity.Property(e => e.DietType).HasMaxLength(200);
            entity.Property(e => e.ActivityLevel).HasMaxLength(100).IsRequired();
            entity.Property(e => e.FitnessGoal).HasMaxLength(200);
            entity.Property(e => e.ExperienceLevel).HasMaxLength(100);
            entity.Property(e => e.Gender).HasMaxLength(40);

            entity.Property(e => e.SleepHours).HasColumnType("decimal(4, 2)");
            entity.Property(e => e.CurrentWeight).HasColumnType("decimal(5, 2)");
            entity.Property(e => e.TargetWeight).HasColumnType("decimal(5, 2)");
            entity.Property(e => e.Height).HasColumnType("decimal(5, 2)");

            entity.Property(e => e.HasInjuries).HasDefaultValue(false);
            entity.Property(e => e.HasEquipment).HasDefaultValue(false);

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())").HasColumnType("datetime");
            entity.Property(e => e.UpdatedAt).HasColumnType("datetime");

            entity.HasIndex(e => e.UserId);

            entity.HasOne(e => e.User).WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Assessments_Users");
        });

        modelBuilder.Entity<WorkoutExerciseSetLog>(entity =>
        {
            entity.ToTable("WorkoutExerciseSetLogs");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ActualWeight).HasColumnType("decimal(10, 2)");
            entity.Property(e => e.LoggedAt).HasDefaultValueSql("(getdate())").HasColumnType("datetime");
            entity.Property(e => e.Completed).HasDefaultValue(false);
            entity.HasIndex(e => new { e.WorkoutExerciseId, e.TraineeId });
            entity.HasIndex(e => new { e.TraineeId, e.LoggedAt });

            entity.HasOne(e => e.WorkoutExercise).WithMany(p => p.SetLogs)
                .HasForeignKey(e => e.WorkoutExerciseId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_WESetLogs_WorkoutExercises");

            entity.HasOne(e => e.Trainee).WithMany()
                .HasForeignKey(e => e.TraineeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_WESetLogs_Trainees");

            entity.HasOne(e => e.Gym).WithMany()
                .HasForeignKey(e => e.GymId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_WESetLogs_Gyms");
        });

        modelBuilder.Entity<MealPlan>(entity =>
        {
            entity.ToTable("MealPlans");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.PlanName).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Goal).HasMaxLength(100).IsRequired();
            entity.Property(e => e.ProteinGrams).HasColumnType("decimal(6,2)");
            entity.Property(e => e.CarbsGrams).HasColumnType("decimal(6,2)");
            entity.Property(e => e.FatGrams).HasColumnType("decimal(6,2)");
            entity.Property(e => e.WaterLiters).HasColumnType("decimal(4,2)");
            entity.Property(e => e.IsAiGenerated).HasDefaultValue(true);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())").HasColumnType("datetime");
            entity.Property(e => e.UpdatedAt).HasColumnType("datetime");
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.GymId);
            entity.HasIndex(e => new { e.UserId, e.IsActive });

            entity.HasOne(e => e.User).WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_MealPlans_Users");

            entity.HasOne(e => e.Assessment).WithMany()
                .HasForeignKey(e => e.AssessmentId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("FK_MealPlans_Assessments");
        });

        modelBuilder.Entity<Meal>(entity =>
        {
            entity.ToTable("Meals");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.MealType).HasMaxLength(50).IsRequired();
            entity.Property(e => e.MealName).HasMaxLength(200).IsRequired();
            entity.Property(e => e.ImageUrl).HasMaxLength(1000);
            entity.Property(e => e.Protein).HasColumnType("decimal(6,2)");
            entity.Property(e => e.Carbs).HasColumnType("decimal(6,2)");
            entity.Property(e => e.Fat).HasColumnType("decimal(6,2)");
            entity.Property(e => e.IsRecommended).HasDefaultValue(true);
            entity.Property(e => e.SortOrder).HasDefaultValue(1);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())").HasColumnType("datetime");
            entity.HasIndex(e => e.MealPlanId);

            entity.HasOne(e => e.MealPlan).WithMany(p => p.Meals)
                .HasForeignKey(e => e.MealPlanId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Meals_MealPlans");
        });

        modelBuilder.Entity<MealItem>(entity =>
        {
            entity.ToTable("MealItems");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.FoodName).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Unit).HasMaxLength(50).IsRequired();
            entity.Property(e => e.Quantity).HasColumnType("decimal(8,2)");
            entity.Property(e => e.Protein).HasColumnType("decimal(6,2)");
            entity.Property(e => e.Carbs).HasColumnType("decimal(6,2)");
            entity.Property(e => e.Fat).HasColumnType("decimal(6,2)");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())").HasColumnType("datetime");
            entity.HasIndex(e => e.MealId);

            entity.HasOne(e => e.Meal).WithMany(p => p.Items)
                .HasForeignKey(e => e.MealId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_MealItems_Meals");
        });

        modelBuilder.Entity<EmailVerificationToken>(entity =>
        {
            entity.ToTable("EmailVerificationTokens");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Token).HasMaxLength(200).IsRequired();
            entity.Property(e => e.CreatedByIp).HasMaxLength(64);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())").HasColumnType("datetime");
            entity.Property(e => e.ExpiresAt).HasColumnType("datetime");
            entity.Property(e => e.UsedAt).HasColumnType("datetime");
            entity.HasIndex(e => e.Token).IsUnique();
            entity.HasIndex(e => new { e.UserId, e.CreatedAt });

            entity.HasOne(e => e.User).WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_EmailVerificationTokens_Users");
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.ToTable("AuditLogs");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Action).HasMaxLength(100).IsRequired();
            entity.Property(e => e.EntityType).HasMaxLength(100);
            entity.Property(e => e.UserName).HasMaxLength(300);
            entity.Property(e => e.UserRole).HasMaxLength(50);
            entity.Property(e => e.Ip).HasMaxLength(64);
            entity.Property(e => e.UserAgent).HasMaxLength(500);
            entity.Property(e => e.TraceId).HasMaxLength(100);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())").HasColumnType("datetime");

            entity.HasIndex(e => e.CreatedAt);
            entity.HasIndex(e => new { e.UserId, e.CreatedAt });
            entity.HasIndex(e => new { e.EntityType, e.EntityId });
            entity.HasIndex(e => new { e.GymId, e.CreatedAt });
        });

        modelBuilder.Entity<DailyNutritionTracking>(entity =>
        {
            entity.ToTable("DailyNutritionTracking");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.TotalProtein).HasColumnType("decimal(6,2)");
            entity.Property(e => e.TotalCarbs).HasColumnType("decimal(6,2)");
            entity.Property(e => e.TotalFat).HasColumnType("decimal(6,2)");
            entity.Property(e => e.WaterIntakeLiters).HasColumnType("decimal(4,2)");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())").HasColumnType("datetime");
            entity.HasIndex(e => new { e.UserId, e.TrackingDate }).IsUnique();

            entity.HasOne(e => e.User).WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_DailyNut_Users");

            entity.HasOne(e => e.MealPlan).WithMany()
                .HasForeignKey(e => e.MealPlanId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("FK_DailyNut_MealPlans");
        });
    }
}
