using FitX.Application.AI;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace FitX.Api.Health;

/// <summary>
/// Reports the currently configured <see cref="IAiProvider"/> as a health datum.
/// Reports <see cref="HealthStatus.Degraded"/> (not Unhealthy) when the provider
/// is the Stub fallback — the app still works, it just isn't talking to a real LLM.
/// </summary>
public class AiProviderHealthCheck : IHealthCheck
{
    private readonly IAiProvider _provider;
    public AiProviderHealthCheck(IAiProvider provider) => _provider = provider;

    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct = default)
    {
        var data = new Dictionary<string, object> { ["provider"] = _provider.Name };
        var result = _provider.Name == "Stub"
            ? HealthCheckResult.Degraded("AI provider is the Stub fallback (no real API key configured).", data: data)
            : HealthCheckResult.Healthy($"AI provider configured: {_provider.Name}", data);
        return Task.FromResult(result);
    }
}
