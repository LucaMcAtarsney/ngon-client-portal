namespace ClientPortal.Infrastructure.Ai;

/// <summary>Settings for the local AI backend (the "Ai" configuration section).</summary>
public class AiOptions
{
    public const string SectionName = "Ai";

    /// <summary>Base URL of the Ollama server.</summary>
    public string Endpoint { get; set; } = "http://localhost:11434";

    /// <summary>Model tag to run, e.g. "qwen2.5:1.5b".</summary>
    public string Model { get; set; } = "qwen2.5:1.5b";

    /// <summary>Upper bound on generated tokens per request.</summary>
    public int MaxTokens { get; set; } = 512;
}
