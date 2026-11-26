using ClientPortal.Application.Ai;

namespace ClientPortal.Application.Common.Interfaces;

/// <summary>
/// Low-level chat completion over a text model. Implemented by a local Ollama
/// client in development; a production build would swap in an Azure OpenAI
/// implementation without touching the application layer.
/// </summary>
public interface IChatModel
{
    /// <summary>Whether the model backend is reachable right now.</summary>
    Task<bool> IsAvailableAsync(CancellationToken ct = default);

    /// <summary>Returns the full completion for a system + user prompt.</summary>
    Task<string> CompleteAsync(string systemPrompt, string userPrompt, CancellationToken ct = default);

    /// <summary>Streams the completion as incremental text deltas.</summary>
    IAsyncEnumerable<string> StreamAsync(string systemPrompt, string userPrompt, CancellationToken ct = default);

    /// <summary>Streams a reply for a full message list (system + conversation).</summary>
    IAsyncEnumerable<string> StreamChatAsync(IReadOnlyList<ChatMessage> messages, CancellationToken ct = default);
}
