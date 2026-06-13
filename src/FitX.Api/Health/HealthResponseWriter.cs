using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace FitX.Api.Health;

internal static class HealthResponseWriter
{
    private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = true };

    /// <summary>Writes the health report as JSON so probes get more than just "Healthy"/"Unhealthy".</summary>
    public static Task WriteAsync(HttpContext ctx, HealthReport report)
    {
        ctx.Response.ContentType = "application/json";

        var payload = new
        {
            status = report.Status.ToString(),
            totalDuration = report.TotalDuration.TotalMilliseconds,
            entries = report.Entries.ToDictionary(
                kv => kv.Key,
                kv => (object)new
                {
                    status = kv.Value.Status.ToString(),
                    description = kv.Value.Description,
                    duration = kv.Value.Duration.TotalMilliseconds,
                    data = kv.Value.Data,
                    exception = kv.Value.Exception?.Message
                })
        };

        return ctx.Response.WriteAsync(JsonSerializer.Serialize(payload, JsonOpts));
    }
}
