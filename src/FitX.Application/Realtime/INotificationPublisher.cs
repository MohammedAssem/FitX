namespace FitX.Application.Realtime;

/// <summary>
/// Fire-and-forget broadcast surface. Application services depend on this
/// interface; the real implementation in the API project pushes through
/// SignalR. Implementations are required to swallow + log delivery failures
/// so a broken socket can never break the calling business operation.
/// </summary>
public interface INotificationPublisher
{
    /// <summary>A plan changed; subscribed clients should refetch.</summary>
    /// <param name="planType">"MealPlan" | "WorkoutPlan" | "Assessment" | ...</param>
    /// <param name="userId">The owning user; goes to their personal channel.</param>
    /// <param name="planId">The affected row's primary key.</param>
    Task PlanUpdatedAsync(string planType, long userId, long planId, string? message = null, CancellationToken ct = default);

    /// <summary>A trainee finished a set. Notifies coaches/admins in the same gym.</summary>
    Task SetCompletedAsync(long gymId, long traineeId, long workoutExerciseId, int setNumber, decimal? actualWeight, int? actualReps, CancellationToken ct = default);

    /// <summary>Generic toast-style notification.</summary>
    Task NotifyUserAsync(long userId, string title, string body, string? severity = null, CancellationToken ct = default);

    /// <summary>Broadcast to everyone in a gym (e.g. announcements from the admin).</summary>
    Task NotifyGymAsync(long gymId, string title, string body, string? severity = null, CancellationToken ct = default);
}
