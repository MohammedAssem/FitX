using System.Net.Http.Json;
using System.Text.Json;
using FitX.Application.Email;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FitX.Infrastructure.Email;

/// <summary>
/// Resend (https://resend.com) implementation. Single endpoint, JSON in / JSON out.
/// The HttpClient gets the same Polly retry + circuit-breaker pipeline as the AI
/// providers (registered in <see cref="Infrastructure.DependencyInjection"/>).
/// </summary>
public class ResendEmailSender : IEmailSender
{
    private readonly HttpClient _http;
    private readonly EmailSettings _email;
    private readonly ResendSettings _resend;
    private readonly ILogger<ResendEmailSender> _log;

    public string Name => "Resend";

    public ResendEmailSender(HttpClient http, IOptions<EmailSettings> email, ILogger<ResendEmailSender> log)
    {
        _email  = email.Value;
        _resend = _email.Resend;
        _log    = log;
        _http   = http;
        _http.BaseAddress = new Uri(_resend.BaseUrl.TrimEnd('/') + "/");
        _http.Timeout = TimeSpan.FromSeconds(_resend.TimeoutSeconds);
        _http.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _resend.ApiKey);
    }

    public async Task<EmailResult> SendAsync(EmailMessage m, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(_resend.ApiKey))
            return EmailResult.Fail("Email:Resend:ApiKey is not configured.");

        var from = m.FromOverride
                ?? (string.IsNullOrWhiteSpace(_email.FromName)
                        ? _email.FromAddress
                        : $"{_email.FromName} <{_email.FromAddress}>");

        var body = new
        {
            from,
            to      = new[] { string.IsNullOrEmpty(m.ToName) ? m.To : $"{m.ToName} <{m.To}>" },
            subject = m.Subject,
            html    = m.HtmlBody,
            text    = m.TextBody,
            reply_to = m.ReplyTo,
            tags    = string.IsNullOrEmpty(m.Tag) ? null : new[] { new { name = "category", value = m.Tag } }
        };

        try
        {
            using var resp = await _http.PostAsJsonAsync("emails", body, ct);
            var raw = await resp.Content.ReadAsStringAsync(ct);
            if (!resp.IsSuccessStatusCode)
            {
                _log.LogWarning("Resend {Status}: {Body}", (int)resp.StatusCode, Trunc(raw));
                return EmailResult.Fail($"Resend {(int)resp.StatusCode}: {Trunc(raw)}");
            }

            string? id = null;
            try
            {
                using var doc = JsonDocument.Parse(raw);
                if (doc.RootElement.TryGetProperty("id", out var idEl))
                    id = idEl.GetString();
            }
            catch { /* shape change, doesn't matter */ }

            return EmailResult.Ok(id);
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Resend send failed (To={To}, Subject={Subject})", m.To, m.Subject);
            return EmailResult.Fail(ex.Message);
        }
    }

    private static string Trunc(string s) => s.Length > 400 ? s[..400] + "…" : s;
}
