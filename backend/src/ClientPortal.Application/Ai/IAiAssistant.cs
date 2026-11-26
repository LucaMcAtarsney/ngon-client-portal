namespace ClientPortal.Application.Ai;

/// <summary>
/// High-level AI features for the portal. Each method gathers the relevant
/// domain context, enforces the same access rules as the rest of the app, and
/// asks the underlying chat model. Streaming methods yield incremental text.
/// </summary>
public interface IAiAssistant
{
    Task<AiStatus> GetStatusAsync(CancellationToken ct = default);

    /// <summary>Summarises a ticket's description and conversation. Null if inaccessible.</summary>
    Task<IAsyncEnumerable<string>?> StreamTicketSummaryAsync(Guid ticketId, string userId, bool isConsultant, CancellationToken ct = default);

    /// <summary>Drafts a consultant reply to a ticket. Null if inaccessible.</summary>
    Task<IAsyncEnumerable<string>?> StreamDraftReplyAsync(Guid ticketId, string userId, bool isConsultant, CancellationToken ct = default);

    /// <summary>Produces a client-facing status digest for a project. Null if inaccessible.</summary>
    Task<IAsyncEnumerable<string>?> StreamProjectDigestAsync(Guid projectId, string userId, bool isConsultant, CancellationToken ct = default);

    /// <summary>Suggests a priority (Low/Medium/High/Critical) for a new ticket.</summary>
    Task<PrioritySuggestion> SuggestPriorityAsync(string title, string description, CancellationToken ct = default);

    /// <summary>
    /// Streams a reply from the in-app "ask ngon" assistant. The conversation is
    /// grounded with portal help and a snapshot of the user's own data (scoped by role).
    /// </summary>
    Task<IAsyncEnumerable<string>> StreamAssistantReplyAsync(
        IReadOnlyList<ChatMessage> conversation, string userId, bool isConsultant, CancellationToken ct = default);
}
