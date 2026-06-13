using FitX.Application.Email;
using Microsoft.Extensions.Logging;

namespace FitX.Infrastructure.Email;

/// <summary>
/// Development fallback. Writes the email to the structured log instead of
/// shipping it — so you can copy a password-reset link out of the console
/// without paying for a transactional email service while iterating.
/// Auto-selected when <c>Email:Provider="Log"</c> or when Resend's API key is blank.
/// </summary>
public class LogEmailSender : IEmailSender
{
    private readonly ILogger<LogEmailSender> _log;
    public LogEmailSender(ILogger<LogEmailSender> log) => _log = log;

    public string Name => "Log";

    public Task<EmailResult> SendAsync(EmailMessage m, CancellationToken ct = default)
    {
        _log.LogInformation(
            "📧 [LogEmail] To={To} Subject=\"{Subject}\" Tag={Tag}\n{Body}",
            m.To, m.Subject, m.Tag ?? "",
            m.TextBody ?? m.HtmlBody ?? "(empty)");
        return Task.FromResult(EmailResult.Ok("log-only"));
    }
}
