using System.Net.Http.Json;
using System.Text.Json;
using FitX.Application.AI;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FitX.Infrastructure.AI;

/// <summary>
/// Google Gemini provider. Uses the <c>generateContent</c> endpoint with
/// <c>responseMimeType=application/json</c> so the response is valid JSON.
/// </summary>
public class GeminiProvider : IAiProvider
{
    private readonly HttpClient _http;
    private readonly GeminiSettings _settings;
    private readonly ILogger<GeminiProvider> _log;

    public string Name => "Gemini";

    public GeminiProvider(HttpClient http, IOptions<AiSettings> ai, ILogger<GeminiProvider> log)
    {
        _settings = ai.Value.Gemini;
        _log = log;
        _http = http;
        _http.BaseAddress = new Uri(_settings.BaseUrl.TrimEnd('/') + "/");
        _http.Timeout = TimeSpan.FromSeconds(_settings.TimeoutSeconds);
    }

    public async Task<string> CompleteJsonAsync(string systemPrompt, string userPrompt, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(_settings.ApiKey))
            throw new InvalidOperationException("Gemini API key is not configured (Ai:Gemini:ApiKey).");

        // Gemini puts the system prompt in `system_instruction` and the rest as `contents`.
        var body = new
        {
            system_instruction = new { parts = new[] { new { text = systemPrompt } } },
            contents = new[]
            {
                new {
                    role = "user",
                    parts = new[] { new { text = userPrompt } }
                }
            },
            generationConfig = new
            {
                responseMimeType = "application/json",
                temperature = 0.7
            }
        };

        var url = $"models/{_settings.Model}:generateContent?key={_settings.ApiKey}";
        using var resp = await _http.PostAsJsonAsync(url, body, ct);
        var raw = await resp.Content.ReadAsStringAsync(ct);
        if (!resp.IsSuccessStatusCode)
        {
            _log.LogWarning("Gemini {Status}: {Body}", (int)resp.StatusCode, raw);
            throw new HttpRequestException($"Gemini {(int)resp.StatusCode}: {Truncate(raw)}");
        }

        using var doc = JsonDocument.Parse(raw);
        var text = doc.RootElement
            .GetProperty("candidates")[0]
            .GetProperty("content")
            .GetProperty("parts")[0]
            .GetProperty("text")
            .GetString();
        return text ?? "{}";
    }

    private static string Truncate(string s) => s.Length > 400 ? s[..400] + "…" : s;
}
