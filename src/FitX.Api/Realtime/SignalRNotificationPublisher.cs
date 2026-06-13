using FitX.Application.Realtime;
using Microsoft.AspNetCore.SignalR;

namespace FitX.Api.Realtime;

/// <summary>
/// SignalR-backed implementation. All catches are swallowed-with-log because
/// pushing a realtime ping is best-effort — a dead socket must never break
/// the audited business operation that triggered the publish.
/// </summary>
public class SignalRNotificationPublisher : INotificationPublisher
{
    private readonly IHubContext<NotificationsHub, INotificationsClient> _hub;
    private readonly ILogger<SignalRNotificationPublisher> _log;

    public SignalRNotificationPublisher(
        IHubContext<NotificationsHub, INotificationsClient> hub,
        ILogger<SignalRNotificationPublisher> log)
    {
        _hub = hub; _log = log;
    }

    public async Task PlanUpdatedAsync(string planType, long userId, long planId, string? message = null, CancellationToken ct = default)
    {
        try
        {
            await _hub.Clients
                .Group(GroupNames.User(userId))
                .PlanUpdated(new PlanUpdatedPayload(planType, planId, userId, message));
        }
        catch (Exception ex)
        {
            _log.LogWarning(ex, "SignalR PlanUpdated push failed (userId={UserId}, plan={Plan})", userId, planType);
        }
    }

    public async Task SetCompletedAsync(long gymId, long traineeId, long workoutExerciseId, int setNumber, decimal? actualWeight, int? actualReps, CancellationToken ct = default)
    {
        try
        {
            await _hub.Clients
                .Group(GroupNames.Gym(gymId))
                .SetCompleted(new SetCompletedPayload(workoutExerciseId, setNumber, traineeId, actualWeight, actualReps));
        }
        catch (Exception ex)
        {
            _log.LogWarning(ex, "SignalR SetCompleted push failed (gymId={GymId}, traineeId={TraineeId})", gymId, traineeId);
        }
    }

    public async Task NotifyUserAsync(long userId, string title, string body, string? severity = null, CancellationToken ct = default)
    {
        try
        {
            await _hub.Clients
                .Group(GroupNames.User(userId))
                .Notification(new NotificationPayload(title, body, severity ?? "info"));
        }
        catch (Exception ex)
        {
            _log.LogWarning(ex, "SignalR NotifyUser push failed (userId={UserId})", userId);
        }
    }

    public async Task NotifyGymAsync(long gymId, string title, string body, string? severity = null, CancellationToken ct = default)
    {
        try
        {
            await _hub.Clients
                .Group(GroupNames.Gym(gymId))
                .Notification(new NotificationPayload(title, body, severity ?? "info"));
        }
        catch (Exception ex)
        {
            _log.LogWarning(ex, "SignalR NotifyGym push failed (gymId={GymId})", gymId);
        }
    }
}
