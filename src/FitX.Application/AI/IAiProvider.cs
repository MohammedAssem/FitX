namespace FitX.Application.AI;

/// <summary>
/// Low-level LLM abstraction. Caller passes a system + user prompt and gets
/// back a STRING that must be valid JSON. Concrete implementations are
/// responsible for forcing JSON output (OpenAI's <c>response_format=json_object</c>,
/// Gemini's <c>responseMimeType=application/json</c>, etc.).
/// </summary>
public interface IAiProvider
{
    /// <summary>The provider identifier — surfaced in responses for debugging.</summary>
    string Name { get; }

    Task<string> CompleteJsonAsync(string systemPrompt, string userPrompt, CancellationToken ct = default);
}
