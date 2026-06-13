namespace FitX.Application.Email;

/// <summary>
/// Transactional email surface. UI-agnostic: services depend on this
/// interface and stay unaware of whether the actual delivery happens via
/// Resend, SendGrid, SMTP, or just a log line.
///
/// All implementations are required to swallow + log delivery failures so a
/// down mail provider can never break the business operation that triggered
/// the send. The return value indicates "we tried" — not "the user received it".
/// </summary>
public interface IEmailSender
{
    /// <summary>Provider identifier — surfaced in /healthz/ready and dev logs.</summary>
    string Name { get; }

    Task<EmailResult> SendAsync(EmailMessage message, CancellationToken ct = default);
}

public class EmailMessage
{
    /// <summary>Recipient address.</summary>
    public required string To { get; set; }

    /// <summary>Recipient display name (rendered as "Name &lt;email&gt;"); optional.</summary>
    public string? ToName { get; set; }

    public required string Subject { get; set; }

    /// <summary>HTML body. Implementations should fall back to <see cref="TextBody"/> when this is null.</summary>
    public string? HtmlBody { get; set; }

    /// <summary>Plain-text fallback. Always provide one — many clients prefer it.</summary>
    public string? TextBody { get; set; }

    /// <summary>Optional override for the From header. Defaults to <c>Email:FromAddress</c> in config.</summary>
    public string? FromOverride { get; set; }

    /// <summary>Optional reply-to. Useful for "contact-us" forms.</summary>
    public string? ReplyTo { get; set; }

    /// <summary>Used for telemetry / threading; opaque to recipients.</summary>
    public string? Tag { get; set; }
}

public class EmailResult
{
    public bool Succeeded { get; init; }
    public string? ProviderMessageId { get; init; }
    public string? Error { get; init; }

    public static EmailResult Ok(string? id = null) => new() { Succeeded = true, ProviderMessageId = id };
    public static EmailResult Fail(string error) => new() { Succeeded = false, Error = error };
}
