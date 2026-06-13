using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace FitX.Api.Realtime;

/// <summary>
/// Single hub at <c>/hubs/notifications</c>. JWT-authenticated. On connect we
/// auto-subscribe each client to:
///   - "user-{userId}" — the personal channel
///   - "gym-{gymId}"   — everyone in the same gym (coach + admin dashboards)
///
/// Services broadcast through <see cref="NotificationPublisher"/> rather than
/// touching this hub directly so the publish API stays UI-agnostic.
/// </summary>
[Authorize]
public class NotificationsHub : Hub<INotificationsClient>
{
    public const string Path = "/hubs/notifications";

    public override async Task OnConnectedAsync()
    {
        var (uid, gid) = ReadClaims();
        if (uid.HasValue) await Groups.AddToGroupAsync(Context.ConnectionId, GroupNames.User(uid.Value));
        if (gid.HasValue) await Groups.AddToGroupAsync(Context.ConnectionId, GroupNames.Gym(gid.Value));
        await base.OnConnectedAsync();
    }

    private (long? userId, long? gymId) ReadClaims()
    {
        var u = Context.User;
        if (u == null) return (null, null);
        long? uid = long.TryParse(
            u.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? u.FindFirstValue(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub), out var x) ? x : null;
        long? gid = long.TryParse(u.FindFirstValue("gymId"), out var y) ? y : null;
        return (uid, gid);
    }
}

/// <summary>
/// Strongly-typed client surface — every server-to-client call must be on this
/// interface. Adding a method here automatically updates the client proxy.
/// </summary>
public interface INotificationsClient
{
    Task PlanUpdated(PlanUpdatedPayload payload);
    Task SetCompleted(SetCompletedPayload payload);
    Task Notification(NotificationPayload payload);
}

public record PlanUpdatedPayload(string PlanType, long PlanId, long UserId, string? Message = null);
public record SetCompletedPayload(long WorkoutExerciseId, int SetNumber, long TraineeId, decimal? ActualWeight, int? ActualReps);
public record NotificationPayload(string Title, string Body, string? Severity = "info");

public static class GroupNames
{
    public static string User(long userId) => $"user-{userId}";
    public static string Gym(long gymId)   => $"gym-{gymId}";
}
