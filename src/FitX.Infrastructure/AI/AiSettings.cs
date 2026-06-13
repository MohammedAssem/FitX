namespace FitX.Infrastructure.AI;

/// <summary>Bound from appsettings.json &gt; "Ai".</summary>
public class AiSettings
{
    /// <summary>Which provider to use at runtime: "Stub" (default, no key needed), "OpenAI", or "Gemini".</summary>
    public string Provider { get; set; } = "Stub";

    public OpenAiSettings OpenAI { get; set; } = new();
    public GeminiSettings Gemini { get; set; } = new();
}

public class OpenAiSettings
{
    public string ApiKey { get; set; } = "";
    public string Model { get; set; } = "gpt-4o-mini";
    public string BaseUrl { get; set; } = "https://api.openai.com/v1";
    public int TimeoutSeconds { get; set; } = 60;
}

public class GeminiSettings
{
    public string ApiKey { get; set; } = "";
    public string Model { get; set; } = "gemini-1.5-flash";
    public string BaseUrl { get; set; } = "https://generativelanguage.googleapis.com/v1beta";
    public int TimeoutSeconds { get; set; } = 60;
}
