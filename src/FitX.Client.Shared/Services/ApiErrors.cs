using System.Text.Json;

namespace FitX.Client.Services;

/// <summary>
/// Shared parser for non-2xx HTTP responses. Knows about three shapes:
///   1) Our custom <c>{ "error": "..." }</c> from <c>Result.Failure(...)</c>
///   2) ASP.NET Core's <c>ValidationProblemDetails</c> auto-400:
///        <c>{ "title": "...", "errors": { "Age": ["..."], ... } }</c>
///   3) Plain text or unknown JSON — falls back to raw body or HTTP status.
/// </summary>
public static class ApiErrors
{
    public static async Task EnsureOkAsync(HttpResponseMessage resp)
    {
        if (resp.IsSuccessStatusCode) return;
        var raw = await resp.Content.ReadAsStringAsync();
        var message = await ParseAsync(resp, raw);
        throw new HttpRequestException(message);
    }

    private static Task<string> ParseAsync(HttpResponseMessage resp, string raw)
    {
        var fallback = $"HTTP {(int)resp.StatusCode}";
        if (string.IsNullOrWhiteSpace(raw)) return Task.FromResult(fallback);

        try
        {
            using var doc = JsonDocument.Parse(raw);
            var root = doc.RootElement;

            // 1) Our shape: { "error": "..." }
            if (root.TryGetProperty("error", out var err) && err.ValueKind == JsonValueKind.String)
            {
                var s = err.GetString();
                if (!string.IsNullOrWhiteSpace(s)) return Task.FromResult(s);
            }

            // 2) ValidationProblemDetails: { "errors": { "Field": ["..."] } }
            if (root.TryGetProperty("errors", out var errs) && errs.ValueKind == JsonValueKind.Object)
            {
                var parts = new List<string>();
                foreach (var prop in errs.EnumerateObject())
                {
                    if (prop.Value.ValueKind != JsonValueKind.Array) continue;
                    foreach (var msg in prop.Value.EnumerateArray())
                    {
                        if (msg.ValueKind == JsonValueKind.String)
                        {
                            var t = msg.GetString();
                            if (!string.IsNullOrWhiteSpace(t))
                                parts.Add(string.IsNullOrEmpty(prop.Name) ? t : $"{prop.Name}: {t}");
                        }
                    }
                }
                if (parts.Count > 0) return Task.FromResult(string.Join("; ", parts));
            }

            // 3) Generic ProblemDetails: { "title": "...", "detail": "..." }
            if (root.TryGetProperty("detail", out var det) && det.ValueKind == JsonValueKind.String)
                return Task.FromResult(det.GetString() ?? fallback);
            if (root.TryGetProperty("title", out var ttl) && ttl.ValueKind == JsonValueKind.String)
                return Task.FromResult(ttl.GetString() ?? fallback);
        }
        catch (JsonException)
        {
            // Not JSON — fall through and return the raw body.
        }

        return Task.FromResult(raw.Length > 500 ? fallback : raw);
    }
}
