using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text.Json;
using ClientPortal.Application.Ai;
using ClientPortal.Application.Common.Interfaces;
using Microsoft.Extensions.Options;

namespace ClientPortal.Infrastructure.Ai;

/// <summary>
/// <see cref="IChatModel"/> backed by a local Ollama server. Talks to the
/// /api/chat endpoint and adapts both one-shot and streaming responses.
/// </summary>
public class OllamaChatModel : IChatModel
{
    private readonly HttpClient _http;
    private readonly AiOptions _options;

    public OllamaChatModel(HttpClient http, IOptions<AiOptions> options)
    {
        _http = http;
        _options = options.Value;
    }

    public async Task<bool> IsAvailableAsync(CancellationToken ct = default)
    {
        try
        {
            using var response = await _http.GetAsync("/api/version", ct);
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    public async Task<string> CompleteAsync(string systemPrompt, string userPrompt, CancellationToken ct = default)
    {
        using var response = await _http.PostAsJsonAsync("/api/chat", BuildBody(systemPrompt, userPrompt, stream: false), ct);
        await ChatHttp.EnsureModelSuccessAsync(response, "Ollama", ct);

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        return doc.RootElement.GetProperty("message").GetProperty("content").GetString()?.Trim() ?? string.Empty;
    }

    public IAsyncEnumerable<string> StreamAsync(
        string systemPrompt,
        string userPrompt,
        CancellationToken ct = default)
    {
        var messages = new object[]
        {
            new { role = "system", content = systemPrompt },
            new { role = "user", content = userPrompt },
        };
        return StreamMessagesAsync(messages, ct);
    }

    public IAsyncEnumerable<string> StreamChatAsync(IReadOnlyList<ChatMessage> messages, CancellationToken ct = default)
    {
        var payload = messages
            .Select(m => (object)new { role = m.Role, content = m.Content })
            .ToArray();
        return StreamMessagesAsync(payload, ct);
    }

    private async IAsyncEnumerable<string> StreamMessagesAsync(
        object[] messages,
        [EnumeratorCancellation] CancellationToken ct)
    {
        var body = new
        {
            model = _options.Model,
            stream = true,
            options = new { num_predict = _options.MaxTokens, temperature = 0.3 },
            messages,
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/chat")
        {
            Content = JsonContent.Create(body),
        };

        using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        await ChatHttp.EnsureModelSuccessAsync(response, "Ollama", ct);

        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var reader = new StreamReader(stream);

        // Ollama streams newline-delimited JSON objects, one chunk per line.
        while (await reader.ReadLineAsync(ct) is { } line)
        {
            if (string.IsNullOrWhiteSpace(line))
                continue;

            string? delta = null;
            try
            {
                using var doc = JsonDocument.Parse(line);
                if (doc.RootElement.TryGetProperty("message", out var message) &&
                    message.TryGetProperty("content", out var content))
                {
                    delta = content.GetString();
                }
            }
            catch (JsonException)
            {
                // Skip malformed lines rather than abort the stream.
            }

            if (!string.IsNullOrEmpty(delta))
                yield return delta;
        }
    }

    private object BuildBody(string systemPrompt, string userPrompt, bool stream) => new
    {
        model = _options.Model,
        stream,
        options = new { num_predict = _options.MaxTokens, temperature = 0.3 },
        messages = new[]
        {
            new { role = "system", content = systemPrompt },
            new { role = "user", content = userPrompt },
        },
    };
}
