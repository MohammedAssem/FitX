using FitX.Application.AI;
using FitX.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace FitX.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IWorkoutService, WorkoutService>();
        services.AddScoped<IExerciseService, ExerciseService>();
        services.AddScoped<IProgressService, ProgressService>();
        services.AddScoped<IGymService, GymService>();
        services.AddScoped<IDietService, DietService>();
        services.AddScoped<ISubscriptionService, SubscriptionService>();
        services.AddScoped<IAttendanceService, AttendanceService>();
        services.AddScoped<IUserManagementService, UserManagementService>();
        services.AddScoped<IContactService, ContactService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IAssessmentService, AssessmentService>();
        services.AddScoped<IMealPlanService, MealPlanService>();
        services.AddScoped<IAuditLogQueryService, AuditLogQueryService>();
        services.AddScoped<IUserDataService, UserDataService>();
        services.AddScoped<IAiService, AiService>();
        services.AddScoped<IReportsService, ReportsService>();
        return services;
    }
}
