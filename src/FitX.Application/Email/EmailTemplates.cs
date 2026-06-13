using System.Net;

namespace FitX.Application.Email;

/// <summary>
/// Static template helpers. Each method returns a fully-populated <see cref="EmailMessage"/>
/// with both HTML and plain-text bodies. Keep the styling minimal and inline so
/// it survives every email client without needing CSS sandboxing tricks.
/// </summary>
public static class EmailTemplates
{
    private const string BrandRed = "#bb152c";
    private const string BrandRedLight = "#ff535b";

    public static EmailMessage PasswordReset(string toEmail, string toName, string resetLink) => new()
    {
        To = toEmail,
        ToName = toName,
        Subject = "Reset your FitX password",
        Tag = "password-reset",
        TextBody =
            $"Hi {toName},\n\n" +
            $"Someone (hopefully you) asked to reset your FitX password.\n" +
            $"Open this link within the next hour to choose a new one:\n\n" +
            $"{resetLink}\n\n" +
            $"If it wasn't you, ignore this email — your password stays unchanged.\n\n" +
            $"— FitX",
        HtmlBody = Wrap(
            heading: "Reset your password",
            body:
                $"<p>Hi {Esc(toName)},</p>" +
                $"<p>Someone (hopefully you) asked to reset your <strong>FitX</strong> password. " +
                $"Click the button below within the next hour to choose a new one.</p>",
            cta: ("Choose a new password", resetLink),
            footer: "If it wasn't you, just ignore this email — your password stays unchanged.")
    };

    public static EmailMessage EmailVerification(string toEmail, string toName, string verifyLink) => new()
    {
        To = toEmail,
        ToName = toName,
        Subject = "Confirm your email — FitX",
        Tag = "email-verification",
        TextBody =
            $"Hi {toName},\n\n" +
            $"Welcome to FitX! Please confirm this is your email address by opening the link below:\n\n" +
            $"{verifyLink}\n\n" +
            $"This link expires in 7 days. If you didn't sign up, you can ignore this message.\n\n" +
            $"— FitX",
        HtmlBody = Wrap(
            heading: "Confirm your email",
            body:
                $"<p>Hi {Esc(toName)},</p>" +
                $"<p>Welcome to <strong>FitX</strong>! Please confirm this is your email by clicking the button below. " +
                $"The link expires in 7 days.</p>",
            cta: ("Confirm my email", verifyLink),
            footer: "If you didn't sign up for FitX, you can safely ignore this email.")
    };

    public static EmailMessage Welcome(string toEmail, string toName, string appUrl) => new()
    {
        To = toEmail,
        ToName = toName,
        Subject = "Welcome to FitX 💪",
        Tag = "welcome",
        TextBody =
            $"Hey {toName},\n\n" +
            $"You're in. Welcome to FitX — your personalised gym + nutrition companion.\n\n" +
            $"Head to {appUrl} to:\n" +
            $"  • Finish your fitness assessment (≈ 2 minutes)\n" +
            $"  • Get an AI-generated workout + meal plan tailored to your goal\n" +
            $"  • Track every set and meal in one place\n\n" +
            $"Got a question? Just reply to this email.\n\n" +
            $"— The FitX team",
        HtmlBody = Wrap(
            heading: "You're in 💪",
            body:
                $"<p>Hey {Esc(toName)},</p>" +
                $"<p>Welcome to <strong>FitX</strong> — your personalised gym + nutrition companion.</p>" +
                $"<p>Head to your dashboard to:</p>" +
                $"<ul style=\"padding-left:18px;line-height:1.7\">" +
                $"<li>Finish your fitness assessment (≈ 2 minutes)</li>" +
                $"<li>Get an AI-generated workout + meal plan tailored to your goal</li>" +
                $"<li>Track every set and meal in one place</li>" +
                $"</ul>",
            cta: ("Open my dashboard", appUrl),
            footer: "Got a question? Just reply to this email — a real human reads it.")
    };

    // ---- internal styling helpers ----

    private static string Esc(string s) => WebUtility.HtmlEncode(s ?? "");

    /// <summary>Builds a consistent branded shell around every transactional email.</summary>
    private static string Wrap(string heading, string body, (string label, string url) cta, string footer)
    {
        return
            $"<div style=\"font-family:system-ui,-apple-system,Segoe UI,sans-serif;max-width:520px;margin:auto;color:#1c1c1c;padding:24px\">" +
            $"<div style=\"display:inline-flex;align-items:center;justify-content:center;width:48px;height:48px;border-radius:12px;background:linear-gradient(135deg,{BrandRed},{BrandRedLight});color:#fff;font-weight:800;font-size:22px;letter-spacing:0.02em\">FX</div>" +
            $"<h2 style=\"color:{BrandRed};margin:18px 0 12px\">{Esc(heading)}</h2>" +
            $"{body}" +
            $"<p style=\"margin:28px 0\">" +
            $"<a href=\"{cta.url}\" style=\"display:inline-block;padding:12px 22px;background:{BrandRed};color:#fff;border-radius:999px;text-decoration:none;font-weight:700\">{Esc(cta.label)}</a>" +
            $"</p>" +
            $"<p style=\"color:#666;font-size:13px\">Or copy &amp; paste this link:<br>" +
            $"<span style=\"word-break:break-all\">{cta.url}</span></p>" +
            $"<hr style=\"border:0;border-top:1px solid #eee;margin:28px 0\">" +
            $"<p style=\"color:#999;font-size:12px\">{Esc(footer)}</p>" +
            $"</div>";
    }
}
