namespace ClientPortal.Application.Ai;

/// <summary>Reports whether the assistant is usable and which model backs it.</summary>
public record AiStatus(bool Available, string Model);

/// <summary>A model-suggested ticket priority with a short justification.</summary>
public record PrioritySuggestion(string Priority, string Reason);

public record SuggestPriorityRequest
{
    public string Title { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
}
