namespace ClientPortal.Application.Ai;

/// <summary>
/// Bounds on an assistant chat request, enforced before the (expensive) model
/// is touched so a client can't blow up the prompt with huge or many messages.
/// </summary>
public static class AiChatLimits
{
    public const int MaxMessages = 12;
    public const int MaxMessageChars = 4000;
    public const int MaxTotalChars = 8000;

    /// <summary>Returns an error message if the request is out of bounds, else null.</summary>
    public static string? Validate(IReadOnlyList<ChatMessage>? messages)
    {
        if (messages is null || messages.Count == 0)
            return "No messages provided.";

        if (messages.Count > MaxMessages)
            return $"Too many messages (max {MaxMessages}).";

        var total = 0;
        foreach (var message in messages)
        {
            var length = message.Content?.Length ?? 0;
            if (length > MaxMessageChars)
                return $"A message is too long (max {MaxMessageChars} characters).";
            total += length;
        }

        if (total > MaxTotalChars)
            return $"The conversation is too long (max {MaxTotalChars} characters).";

        return null;
    }
}
