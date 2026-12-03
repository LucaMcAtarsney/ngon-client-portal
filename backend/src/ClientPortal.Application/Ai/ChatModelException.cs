namespace ClientPortal.Application.Ai;

/// <summary>
/// Raised when the chat model backend returns an error (bad key, unknown model,
/// unreachable host). Carries a human-readable reason so the API can surface it
/// instead of a blank 500.
/// </summary>
public class ChatModelException : Exception
{
    public ChatModelException(string message) : base(message) { }
}
