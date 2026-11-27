namespace ClientPortal.Application.Ai;

/// <summary>Reports whether the assistant is usable and which model backs it.</summary>
public record AiStatus(bool Available, string Model);

/// <summary>A model-suggested ticket priority with a short justification.</summary>
public record PrioritySuggestion(string Priority, string Reason);

public record SuggestPriorityRequest
{
    [System.ComponentModel.DataAnnotations.MaxLength(300)]
    public string Title { get; init; } = string.Empty;

    [System.ComponentModel.DataAnnotations.MaxLength(4000)]
    public string Description { get; init; } = string.Empty;
}

/// <summary>A single turn in an assistant conversation. Role is "user" or "assistant".</summary>
public record ChatMessage(string Role, string Content);

public record AssistantChatRequest
{
    public IReadOnlyList<ChatMessage> Messages { get; init; } = new List<ChatMessage>();
}
