using System.Text.Json;
using ClientPortal.Application.Ai;

namespace ClientPortal.Infrastructure.Ai;

internal static class ChatHttp
{
    /// <summary>
    /// Throws a <see cref="ChatModelException"/> with the provider's own error
    /// message when the response isn't successful, so the cause (e.g. "model not
    /// found", "invalid api key") reaches the caller instead of a blank 500.
    /// </summary>
    public static async Task EnsureModelSuccessAsync(HttpResponseMessage response, string provider, CancellationToken ct)
    {
        if (response.IsSuccessStatusCode)
            return;

        var body = await response.Content.ReadAsStringAsync(ct);
        var detail = ExtractMessage(body);
        var reason = string.IsNullOrWhiteSpace(detail) ? body : detail;

        throw new ChatModelException(
            $"The {provider} model returned {(int)response.StatusCode} {response.StatusCode}" +
            (string.IsNullOrWhiteSpace(reason) ? "." : $": {Trim(reason)}"));
    }

    /// <summary>Pulls a message out of common error-body shapes (OpenAI/Ollama).</summary>
    private static string? ExtractMessage(string body)
    {
        if (string.IsNullOrWhiteSpace(body))
            return null;
        try
        {
            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;
            if (root.TryGetProperty("error", out var error))
            {
                if (error.ValueKind == JsonValueKind.String)
                    return error.GetString();
                if (error.TryGetProperty("message", out var m))
                    return m.GetString();
            }
            if (root.TryGetProperty("message", out var msg))
                return msg.GetString();
        }
        catch (JsonException)
        {
            // Not JSON — fall back to the raw body.
        }
        return null;
    }

    private static string Trim(string s) => s.Length <= 300 ? s : s[..300] + "…";
}
