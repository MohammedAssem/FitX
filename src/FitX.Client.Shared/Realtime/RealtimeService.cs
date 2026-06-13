using FitX.Client.Auth;
using Microsoft.AspNetCore.SignalR.Client;

namespace FitX.Client.Realtime;

/// <summary>
/// Lazily-built singleton SignalR connection. Pages and components
/// subscribe via the C# events below — no JS interop required.
///
/// Auto-reconnects with the default backoff (0s, 2s, 10s, 30s, then forever
/// at 30s intervals). Authentication uses the access token from local storage
/// each time the URL is built, so a fresh token after refresh is picked up
/// automatically.
/// </summary>
public class RealtimeService : IAsyncDisposable
{
    private readonly NavigationManagerProxy _nav;
    private readonly TokenStore _tokens;
    private HubConnection? _connection;
    private readonly SemaphoreSlim _connectGate = new(1, 1);

    public RealtimeService(NavigationManagerProxy nav, TokenStore tokens)
    {
        _nav = nav; _tokens = tokens;
    }

    // ---- Public events — fire on the SynchronizationContext that called Start. ----
    public event Action<PlanUpdatedDto>? PlanUpdated;
    public event Action<SetCompletedDto>? SetCompleted;
    public event Action<NotificationDto>? Notification;
    public event Action<HubConnectionState>? StateChanged;

    public HubConnectionState State => _connection?.State ?? HubConnectionState.Disconnected;

    /// <summary>
    /// Ensure the hub connection is up. Safe to call repeatedly — the gate
    /// makes overlapping calls coalesce to a single connect attempt.
    /// </summary>
    public async Task StartAsync(CancellationToken ct = default)
    {
        await _connectGate.WaitAsync(ct);
        try
        {
            if (_connection is { State: HubConnectionState.Connected or HubConnectionState.Connecting or HubConnectionState.Reconnecting })
                return;

            var hubUrl = new Uri(new Uri(_nav.BaseUri), "hubs/notifications").ToString();

            _connection = new HubConnectionBuilder()
                .WithUrl(hubUrl, options =>
                {
                    options.AccessTokenProvider = async () =>
                        await _tokens.GetAccessTokenAsync();
                })
                .WithAutomaticReconnect()    // 0s, 2s, 10s, 30s, then every 30s
                .Build();

            _connection.On<PlanUpdatedDto>("PlanUpdated",   p => PlanUpdated?.Invoke(p));
            _connection.On<SetCompletedDto>("SetCompleted", p => SetCompleted?.Invoke(p));
            _connection.On<NotificationDto>("Notification", p => Notification?.Invoke(p));

            _connection.Closed       += _    => { StateChanged?.Invoke(HubConnectionState.Disconnected); return Task.CompletedTask; };
            _connection.Reconnecting += _    => { StateChanged?.Invoke(HubConnectionState.Reconnecting); return Task.CompletedTask; };
            _connection.Reconnected  += _    => { StateChanged?.Invoke(HubConnectionState.Connected);    return Task.CompletedTask; };

            await _connection.StartAsync(ct);
            StateChanged?.Invoke(HubConnectionState.Connected);
        }
        catch
        {
            // Best-effort — real-time is a nice-to-have, never block the UI on it.
        }
        finally
        {
            _connectGate.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection != null)
        {
            await _connection.DisposeAsync();
            _connection = null;
        }
        _connectGate.Dispose();
    }
}

// Server-payload shapes — match the records in Api/Realtime/NotificationsHub.cs.
public record PlanUpdatedDto(string PlanType, long PlanId, long UserId, string? Message);
public record SetCompletedDto(long WorkoutExerciseId, int SetNumber, long TraineeId, decimal? ActualWeight, int? ActualReps);
public record NotificationDto(string Title, string Body, string? Severity);

/// <summary>
/// Tiny wrapper around <see cref="Microsoft.AspNetCore.Components.NavigationManager"/>
/// so this service can be constructed without taking a Blazor framework dependency
/// directly — keeps unit-testing easy. Registered in Program.cs.
/// </summary>
public class NavigationManagerProxy
{
    public string BaseUri { get; }
    public NavigationManagerProxy(Microsoft.AspNetCore.Components.NavigationManager nav) => BaseUri = nav.BaseUri;
}
