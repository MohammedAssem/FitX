using System;
using System.Collections.Generic;
using FitX.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FitX.Infrastructure.Persistence;

public partial class FitCoatchDbContext : DbContext, FitX.Application.Interfaces.IApplicationDbContext
{
    public FitCoatchDbContext(DbContextOptions<FitCoatchDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Attendance> Attendances { get; set; }

    public virtual DbSet<Coach> Coaches { get; set; }

    public virtual DbSet<DietMeal> DietMeals { get; set; }

    public virtual DbSet<DietPlan> DietPlans { get; set; }

    public virtual DbSet<Exercise> Exercises { get; set; }

    public virtual DbSet<ExerciseBenefit> ExerciseBenefits { get; set; } = null!;

    public virtual DbSet<ExerciseMistake> ExerciseMistakes { get; set; } = null!;

    public virtual DbSet<ExerciseStep> ExerciseSteps { get; set; } = null!;

    public virtual DbSet<ExerciseLog> ExerciseLogs { get; set; }

    public virtual DbSet<Gym> Gyms { get; set; }

    public virtual DbSet<Notification> Notifications { get; set; }

    public virtual DbSet<Payment> Payments { get; set; }

    public virtual DbSet<ProgressLog> ProgressLogs { get; set; }

    public virtual DbSet<Subscription> Subscriptions { get; set; }

    public virtual DbSet<Trainee> Trainees { get; set; }

    public virtual DbSet<Users> Users { get; set; }

    public virtual DbSet<WorkoutDay> WorkoutDays { get; set; }

    public virtual DbSet<WorkoutExercise> WorkoutExercises { get; set; }

    public virtual DbSet<WorkoutPlan> WorkoutPlans { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Attendance>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Attendan__3214EC07B19360B7");

            entity.ToTable("Attendance");

            entity.Property(e => e.CheckInTime).HasColumnType("datetime");
            entity.Property(e => e.CheckOutTime).HasColumnType("datetime");

            entity.HasOne(d => d.Gym).WithMany(p => p.Attendances)
                .HasForeignKey(d => d.GymId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Attendance_Gyms");

            entity.HasOne(d => d.Trainee).WithMany(p => p.Attendances)
                .HasForeignKey(d => d.TraineeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Attendance_Trainees");
        });

        modelBuilder.Entity<Coach>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Coaches__3214EC071AADA7FB");

            entity.HasIndex(e => e.UserId, "UQ__Coaches__1788CC4D5FFAE792").IsUnique();

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");

            entity.HasOne(d => d.Gym).WithMany(p => p.Coaches)
                .HasForeignKey(d => d.GymId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Coaches_Gyms");

            entity.HasOne(d => d.User).WithOne(p => p.Coach)
                .HasForeignKey<Coach>(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Coaches_Users");
        });

        modelBuilder.Entity<DietMeal>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__DietMeal__3214EC07116CADC6");

            entity.Property(e => e.Carbs).HasColumnType("decimal(5, 2)");
            entity.Property(e => e.Fats).HasColumnType("decimal(5, 2)");
            entity.Property(e => e.MealName).HasMaxLength(100);
            entity.Property(e => e.Protein).HasColumnType("decimal(5, 2)");

            entity.HasOne(d => d.DietPlan).WithMany(p => p.DietMeals)
                .HasForeignKey(d => d.DietPlanId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_DietMeals_DietPlans");
        });

        modelBuilder.Entity<DietPlan>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__DietPlan__3214EC0718EAFCB4");

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Title).HasMaxLength(150);

            entity.HasOne(d => d.Coach).WithMany(p => p.DietPlans)
                .HasForeignKey(d => d.CoachId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_DietPlans_Coaches");

            entity.HasOne(d => d.Gym).WithMany(p => p.DietPlans)
                .HasForeignKey(d => d.GymId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_DietPlans_Gyms");

            entity.HasOne(d => d.Trainee).WithMany(p => p.DietPlans)
                .HasForeignKey(d => d.TraineeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_DietPlans_Trainees");
        });

        modelBuilder.Entity<Exercise>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Exercise__3214EC07370AF850");

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.ImageUrl).HasMaxLength(1000);
            entity.Property(e => e.Name).HasMaxLength(300);
            entity.Property(e => e.TargetMuscle).HasMaxLength(200);
            entity.Property(e => e.VideoUrl).HasMaxLength(1000);
            // FitDb 2026-05-14 additions
            entity.Property(e => e.DifficultyLevel).HasMaxLength(100);
            entity.Property(e => e.ArabicName).HasMaxLength(200);
            entity.Property(e => e.Equipment).HasMaxLength(200);
            entity.Property(e => e.SetsCount).HasMaxLength(40);
            entity.Property(e => e.Reps).HasMaxLength(40);
            entity.Property(e => e.RestTime).HasMaxLength(40);
            entity.Property(e => e.ExerciseType).HasMaxLength(100);
            entity.Property(e => e.IsFeatured).HasDefaultValue(false);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
        });

        modelBuilder.Entity<ExerciseStep>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.ToTable("ExerciseSteps");
            entity.HasOne(e => e.Exercise).WithMany(p => p.ExerciseSteps)
                .HasForeignKey(e => e.ExerciseId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ExerciseSteps_Exercises");
        });

        modelBuilder.Entity<ExerciseBenefit>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.ToTable("ExerciseBenefits");
            entity.Property(e => e.Benefit).HasMaxLength(1000);
            entity.HasOne(e => e.Exercise).WithMany(p => p.ExerciseBenefits)
                .HasForeignKey(e => e.ExerciseId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ExerciseBenefits_Exercises");
        });

        modelBuilder.Entity<ExerciseMistake>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.ToTable("ExerciseMistakes");
            entity.Property(e => e.Mistake).HasMaxLength(1000);
            entity.HasOne(e => e.Exercise).WithMany(p => p.ExerciseMistakes)
                .HasForeignKey(e => e.ExerciseId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ExerciseMistakes_Exercises");
        });

        modelBuilder.Entity<ExerciseLog>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Exercise__3214EC07DC7EB71A");

            entity.Property(e => e.ActualWeight).HasColumnType("decimal(5, 2)");
            entity.Property(e => e.LoggedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");

            entity.HasOne(d => d.Gym).WithMany(p => p.ExerciseLogs)
                .HasForeignKey(d => d.GymId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ExerciseLogs_Gyms");

            entity.HasOne(d => d.Trainee).WithMany(p => p.ExerciseLogs)
                .HasForeignKey(d => d.TraineeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ExerciseLogs_Trainees");

            entity.HasOne(d => d.WorkoutExercise).WithMany(p => p.ExerciseLogs)
                .HasForeignKey(d => d.WorkoutExerciseId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ExerciseLogs_WorkoutExercises");
        });

        modelBuilder.Entity<Gym>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Gyms__3214EC07D8A4511C");

            entity.HasIndex(e => e.Slug, "UQ__Gyms__BC7B5FB6B06DDE95").IsUnique();

            entity.Property(e => e.Address).HasMaxLength(600);
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.EndDate).HasColumnType("datetime");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.LogoUrl).HasMaxLength(1000);
            entity.Property(e => e.Name).HasMaxLength(300);
            entity.Property(e => e.PhoneNumber).HasMaxLength(40);
            entity.Property(e => e.Slug).HasMaxLength(200);
            entity.Property(e => e.StartDate).HasColumnType("datetime");
            // FitDb 2026-05-14: inline logo storage (base64 or path); nvarchar(MAX).
            entity.Property(e => e.Logo);
        });

        modelBuilder.Entity<Notification>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Notifica__3214EC076E940E84");

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Title).HasMaxLength(150);

            entity.HasOne(d => d.User).WithMany(p => p.Notifications)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Notifications_Users");
        });

        modelBuilder.Entity<Payment>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Payments__3214EC076D90EA37");

            entity.Property(e => e.Amount).HasColumnType("decimal(10, 2)");
            entity.Property(e => e.PaidAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");

            entity.HasOne(d => d.Subscription).WithMany(p => p.Payments)
                .HasForeignKey(d => d.SubscriptionId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Payments_Subscriptions");
        });

        modelBuilder.Entity<ProgressLog>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Progress__3214EC073DE789D9");

            entity.Property(e => e.Arm).HasColumnType("decimal(5, 2)");
            entity.Property(e => e.BodyFatPercentage).HasColumnType("decimal(5, 2)");
            entity.Property(e => e.Chest).HasColumnType("decimal(5, 2)");
            entity.Property(e => e.LoggedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Waist).HasColumnType("decimal(5, 2)");
            entity.Property(e => e.Weight).HasColumnType("decimal(5, 2)");

            entity.HasOne(d => d.Gym).WithMany(p => p.ProgressLogs)
                .HasForeignKey(d => d.GymId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ProgressLogs_Gyms");

            entity.HasOne(d => d.Trainee).WithMany(p => p.ProgressLogs)
                .HasForeignKey(d => d.TraineeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ProgressLogs_Trainees");
        });

        modelBuilder.Entity<Subscription>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Subscrip__3214EC073367FE3D");

            entity.Property(e => e.Price).HasColumnType("decimal(10, 2)");
            entity.Property(e => e.Currency).HasMaxLength(3).IsFixedLength().HasDefaultValue("USD");

            entity.HasOne(d => d.Gym).WithMany(p => p.Subscriptions)
                .HasForeignKey(d => d.GymId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Subscriptions_Gyms");

            entity.HasOne(d => d.Trainee).WithMany(p => p.Subscriptions)
                .HasForeignKey(d => d.TraineeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Subscriptions_Trainees");
        });

        modelBuilder.Entity<Trainee>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Trainees__3214EC077974575D");

            entity.HasIndex(e => e.UserId, "UQ__Trainees__1788CC4DD578DE12").IsUnique();

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Goal).HasMaxLength(100);
            entity.Property(e => e.Height).HasColumnType("decimal(5, 2)");
            entity.Property(e => e.Weight).HasColumnType("decimal(5, 2)");

            entity.HasOne(d => d.Gym).WithMany(p => p.Trainees)
                .HasForeignKey(d => d.GymId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Trainees_Gyms");

            entity.HasOne(d => d.User).WithOne(p => p.Trainee)
                .HasForeignKey<Trainee>(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Trainees_Users");
        });

        modelBuilder.Entity<Users>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Users__3214EC07CF60C843");

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Email).HasMaxLength(300);
            entity.Property(e => e.FullName).HasMaxLength(300);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.PhoneNumber).HasMaxLength(40);
            entity.Property(e => e.ProfileImageUrl).HasMaxLength(1000);

            // FitDb 2026-05-16: profile / fitness columns. DB uses lowercase names for some.
            entity.Property(e => e.Age).HasColumnName("age");
            entity.Property(e => e.Height).HasColumnName("height");
            entity.Property(e => e.Weight).HasColumnName("weight");
            entity.Property(e => e.Gender).HasMaxLength(100);
            entity.Property(e => e.Target).HasColumnName("target").HasMaxLength(200);
            entity.Property(e => e.LevelOfExperience).HasMaxLength(400);

            // Auth hardening
            entity.Property(e => e.FailedLoginCount).HasDefaultValue(0);
            entity.Property(e => e.LockoutUntil).HasColumnType("datetime");
            entity.Property(e => e.LastLoginAt).HasColumnType("datetime");
            entity.Property(e => e.LastLoginIp).HasMaxLength(64);
            entity.Property(e => e.EmailVerifiedAt).HasColumnType("datetime");
            entity.Property(e => e.TimeZone).HasMaxLength(64).HasDefaultValue("UTC");

            entity.HasOne(d => d.Gym).WithMany(p => p.Users)
                .HasForeignKey(d => d.GymId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Users_Gyms");
        });

        modelBuilder.Entity<WorkoutDay>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__WorkoutD__3214EC076DEF857D");

            entity.Property(e => e.DayName).HasMaxLength(50);

            entity.HasOne(d => d.WorkoutPlan).WithMany(p => p.WorkoutDays)
                .HasForeignKey(d => d.WorkoutPlanId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_WorkoutDays_WorkoutPlans");
        });

        modelBuilder.Entity<WorkoutExercise>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__WorkoutE__3214EC07B3F1D873");

            entity.Property(e => e.Notes).HasMaxLength(1000);
            entity.Property(e => e.Weight).HasColumnType("decimal(5, 2)");
            // FitDb 2026-05-14 tracking columns
            entity.Property(e => e.IsCompleted).HasDefaultValue(false);
            entity.Property(e => e.ActualWeight).HasColumnType("decimal(10, 2)");
            entity.Property(e => e.Status).HasMaxLength(100);

            entity.HasOne(d => d.Exercise).WithMany(p => p.WorkoutExercises)
                .HasForeignKey(d => d.ExerciseId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_WorkoutExercises_Exercises");

            entity.HasOne(d => d.WorkoutDay).WithMany(p => p.WorkoutExercises)
                .HasForeignKey(d => d.WorkoutDayId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_WorkoutExercises_WorkoutDays");
        });

        modelBuilder.Entity<WorkoutPlan>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__WorkoutP__3214EC07225733F7");

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Title).HasMaxLength(150);

            entity.HasOne(d => d.Coach).WithMany(p => p.WorkoutPlans)
                .HasForeignKey(d => d.CoachId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_WorkoutPlans_Coaches");

            entity.HasOne(d => d.Gym).WithMany(p => p.WorkoutPlans)
                .HasForeignKey(d => d.GymId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_WorkoutPlans_Gyms");

            entity.HasOne(d => d.Trainee).WithMany(p => p.WorkoutPlans)
                .HasForeignKey(d => d.TraineeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_WorkoutPlans_Trainees");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}


