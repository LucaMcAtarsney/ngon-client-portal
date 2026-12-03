namespace ClientPortal.Infrastructure.Ai;

/// <summary>Settings for the AI backend (the "Ai" configuration section).</summary>
public class AiOptions
{
    public const string SectionName = "Ai";

    /// <summary>
    /// Which model backend to use: "ollama" (local, default) or "openai" (any
    /// OpenAI-compatible chat API — Groq, OpenAI, Azure OpenAI, OpenRouter…).
    /// </summary>
    public string Provider { get; set; } = "ollama";

    /// <summary>
    /// Base URL. For Ollama, the server root (e.g. http://localhost:11434).
    /// For OpenAI-compatible, the API base (e.g. https://api.groq.com/openai/v1).
    /// </summary>
    public string Endpoint { get; set; } = "http://localhost:11434";

    /// <summary>Model name/tag, e.g. "qwen2.5:3b" (Ollama) or "llama-3.1-8b-instant" (Groq).</summary>
    public string Model { get; set; } = "qwen2.5:3b";

    /// <summary>API key for the OpenAI-compatible provider. Unused by Ollama.</summary>
    public string? ApiKey { get; set; }

    /// <summary>Upper bound on generated tokens per request.</summary>
    public int MaxTokens { get; set; } = 512;

    public bool IsOpenAi => string.Equals(Provider, "openai", StringComparison.OrdinalIgnoreCase);
}
