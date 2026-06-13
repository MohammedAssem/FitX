namespace FitX.Infrastructure.Email;

/// <summary>Bound from <c>appsettings.json &gt; Email</c>.</summary>
public class EmailSettings
{
    /// <summary>"Log" (default, prints to ILogger) or "Resend".</summary>
    public string Provider { get; set; } = "Log";

    /// <summary>Default From address. Required for any non-Log provider.</summary>
    public string FromAddress { get; set; } = "noreply@fitx.app";
    public string FromName { get; set; } = "FitX";

    /// <summary>
    /// Base URL the user clicks back to for password reset / email verification
    /// links. Should be the public origin of the API hosting the Blazor app.
    /// </summary>
    public string PublicBaseUrl { get; set; } = "https://localhost:7100";

    public ResendSettings Resend { get; set; } = new();
}

public class ResendSettings
{
    public string ApiKey { get; set; } = "";
    public string BaseUrl { get; set; } = "https://api.resend.com";
    public int TimeoutSeconds { get; set; } = 20;
}
