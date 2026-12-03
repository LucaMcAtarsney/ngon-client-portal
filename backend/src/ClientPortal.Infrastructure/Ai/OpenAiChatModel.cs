using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text.Json;
using ClientPortal.Application.Ai;
using ClientPortal.Application.Common.Interfaces;
using Microsoft.Extensions.Options;

namespace ClientPortal.Infrastructure.Ai;

/// <summary>
/// <see cref="IChatModel"/> over any OpenAI-compatible chat-completions API
/// (Groq, OpenAI, Azure OpenAI, OpenRouter…). Selected when Ai:Provider is
/// "openai". The base URL + API key + model come from configuration, so the
/// same build runs locally on Ollama and in the cloud on a hosted model.
/// </summary>
public class OpenAiChatModel : IChatModel
{
    private readonly HttpClient _http;
    private readonly AiOptions _options;

    public OpenAiChatModel(HttpClient http, IOptions<AiOptions> options)
    {
        _http = http;
        _options = options.Value;
        if (!string.IsNullOrWhiteSpace(_options.ApiKey))
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey);
    }

    // Available when an API key is configured; a bad key surfaces per-request.
    public Task<bool> IsAvailableAsync(CancellationToken ct = default) =>
        Task.FromResult(!string.IsNullOrWhiteSpace(_options.ApiKey));

    public async Task<string> CompleteAsync(string systemPrompt, string userPrompt, CancellationToken ct = default)
    {
        var messages = new[]
        {
            new ChatMessage("system", systemPrompt),
            new ChatMessage("user", userPrompt),
        };
        using var response = await _http.PostAsJsonAsync("chat/completions", Body(messages, stream: false), ct);
        await ChatHttp.EnsureModelSuccessAsync(response, "AI", ct);

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        return doc.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString()?.Trim()
            ?? string.Empty;
    }

    public IAsyncEnumerable<string> StreamAsync(string systemPrompt, string userPrompt, CancellationToken ct = default) =>
        StreamMessagesAsync(new[]
        {
            new ChatMessage("system", systemPrompt),
            new ChatMessage("user", userPrompt),
        }, ct);

    public IAsyncEnumerable<string> StreamChatAsync(IReadOnlyList<ChatMessage> messages, CancellationToken ct = default) =>
        StreamMessagesAsync(messages, ct);

    private async IAsyncEnumerable<string> StreamMessagesAsync(
        IReadOnlyList<ChatMessage> messages, [EnumeratorCancellation] CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "chat/completions")
        {
            Content = JsonContent.Create(Body(messages, stream: true)),
        };

        using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        await ChatHttp.EnsureModelSuccessAsync(response, "AI", ct);

        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var reader = new StreamReader(stream);

        // OpenAI streams Server-Sent Events: lines like `data: {json}`, ending `data: [DONE]`.
        while (await reader.ReadLineAsync(ct) is { } line)
        {
            var delta = ExtractStreamDelta(line);
            if (!string.IsNullOrEmpty(delta))
                yield return delta;
        }
    }

    /// <summary>Extracts the content delta from one SSE line, or null if there is none.</summary>
    public static string? ExtractStreamDelta(string line)
    {
        if (string.IsNullOrWhiteSpace(line) || !line.StartsWith("data:", StringComparison.Ordinal))
            return null;

        var payload = line["data:".Length..].Trim();
        if (payload is "[DONE]" or "")
            return null;

        try
        {
            using var doc = JsonDocument.Parse(payload);
            var choices = doc.RootElement.GetProperty("choices");
            if (choices.GetArrayLength() == 0)
                return null;

            return choices[0].TryGetProperty("delta", out var delta) && delta.TryGetProperty("content", out var content)
                ? content.GetString()
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private object Body(IReadOnlyList<ChatMessage> messages, bool stream) => new
    {
        model = _options.Model,
        stream,
        max_tokens = _options.MaxTokens,
        temperature = 0.3,
        messages = messages.Select(m => new { role = m.Role, content = m.Content }).ToArray(),
    };
}
