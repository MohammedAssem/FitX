using System.Net.Http.Json;
using System.Text.Json;
using FitX.Application.AI;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FitX.Infrastructure.AI;

/// <summary>
/// OpenAI Chat Completions provider. Uses <c>response_format=json_object</c>
/// so the model is forced to return valid JSON.
/// </summary>
public class OpenAiProvider : IAiProvider
{
    private readonly HttpClient _http;
    private readonly OpenAiSettings _settings;
    private readonly ILogger<OpenAiProvider> _log;

    public string Name => "OpenAI";

    public OpenAiProvider(HttpClient http, IOptions<AiSettings> ai, ILogger<OpenAiProvider> log)
    {
        _settings = ai.Value.OpenAI;
        _log = log;
        _http = http;
        _http.BaseAddress = new Uri(_settings.BaseUrl.TrimEnd('/') + "/");
        _http.Timeout = TimeSpan.FromSeconds(_settings.TimeoutSeconds);
        _http.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _settings.ApiKey);
    }

    public async Task<string> CompleteJsonAsync(string systemPrompt, string userPrompt, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(_settings.ApiKey))
            throw new InvalidOperationException("OpenAI API key is not configured (Ai:OpenAI:ApiKey).");

        var body = new
        {
            model = _settings.Model,
            response_format = new { type = "json_object" },
            messages = new object[]
            {
                new { role = "system", content = systemPrompt },
                new { role = "user",   content = userPrompt }
            },
            temperature = 0.7
        };

        using var resp = await _http.PostAsJsonAsync("chat/completions", body, ct);
        var raw = await resp.Content.ReadAsStringAsync(ct);
        if (!resp.IsSuccessStatusCode)
        {
            _log.LogWarning("OpenAI {Status}: {Body}", (int)resp.StatusCode, raw);
            throw new HttpRequestException($"OpenAI {(int)resp.StatusCode}: {Truncate(raw)}");
        }

        using var doc = JsonDocument.Parse(raw);
        var content = doc.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString();
        return content ?? "{}";
    }

    private static string Truncate(string s) => s.Length > 400 ? s[..400] + "…" : s;
}
