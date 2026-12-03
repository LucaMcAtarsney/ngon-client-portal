using ClientPortal.Application.Ai;
using ClientPortal.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ClientPortal.Api.Controllers;

[Authorize]
[EnableRateLimiting("per-user-ai")]
public class AiController : ApiControllerBase
{
    private readonly IAiAssistant _ai;

    public AiController(IAiAssistant ai) => _ai = ai;

    /// <summary>Reports whether the local model is reachable and which one it is.</summary>
    [HttpGet("status")]
    public async Task<ActionResult<AiStatus>> Status(CancellationToken ct) =>
        Ok(await _ai.GetStatusAsync(ct));

    /// <summary>Streams a plain-text summary of a ticket thread.</summary>
    [HttpGet("tickets/{id:guid}/summary")]
    public Task TicketSummary(Guid id, CancellationToken ct) =>
        StreamOrNotFound(_ai.StreamTicketSummaryAsync(id, CurrentUserId, IsConsultant, ct), ct);

    /// <summary>Streams a drafted consultant reply to a ticket. Consultants only.</summary>
    [Authorize(Roles = Roles.Consultant)]
    [HttpGet("tickets/{id:guid}/draft-reply")]
    public Task DraftReply(Guid id, CancellationToken ct) =>
        StreamOrNotFound(_ai.StreamDraftReplyAsync(id, CurrentUserId, IsConsultant, ct), ct);

    /// <summary>Streams a client-facing status digest for a project.</summary>
    [HttpGet("projects/{id:guid}/digest")]
    public Task ProjectDigest(Guid id, CancellationToken ct) =>
        StreamOrNotFound(_ai.StreamProjectDigestAsync(id, CurrentUserId, IsConsultant, ct), ct);

    /// <summary>Suggests a priority for a ticket being drafted.</summary>
    [HttpPost("suggest-priority")]
    public async Task<ActionResult<PrioritySuggestion>> SuggestPriority(SuggestPriorityRequest request, CancellationToken ct)
    {
        try
        {
            return Ok(await _ai.SuggestPriorityAsync(request.Title, request.Description, ct));
        }
        catch (ChatModelException ex)
        {
            return StatusCode(StatusCodes.Status502BadGateway, new { message = ex.Message });
        }
    }

    /// <summary>Streams a reply from the in-app "ask ngon" assistant.</summary>
    [HttpPost("chat")]
    [RequestSizeLimit(64_000)]
    public async Task Chat(AssistantChatRequest request, CancellationToken ct)
    {
        var validationError = AiChatLimits.Validate(request.Messages);
        if (validationError is not null)
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
            await Response.WriteAsJsonAsync(new { message = validationError }, ct);
            return;
        }

        var chunks = await _ai.StreamAssistantReplyAsync(request.Messages, CurrentUserId, IsConsultant, ct);
        await StreamAsync(chunks, ct);
    }

    private async Task StreamOrNotFound(Task<IAsyncEnumerable<string>?> source, CancellationToken ct)
    {
        var chunks = await source;
        if (chunks is null)
        {
            Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }
        await StreamAsync(chunks, ct);
    }

    /// <summary>
    /// Streams text chunks. If the model errors before any output, surfaces the
    /// reason as a 502 JSON body; if it errors mid-stream, stops cleanly.
    /// </summary>
    private async Task StreamAsync(IAsyncEnumerable<string> chunks, CancellationToken ct)
    {
        var started = false;
        await using var enumerator = chunks.GetAsyncEnumerator(ct);
        while (true)
        {
            try
            {
                if (!await enumerator.MoveNextAsync())
                    break;
            }
            catch (ChatModelException ex) when (!started)
            {
                Response.StatusCode = StatusCodes.Status502BadGateway;
                await Response.WriteAsJsonAsync(new { message = ex.Message }, ct);
                return;
            }
            catch (ChatModelException)
            {
                return; // already streaming; can't change the status, so just stop
            }

            if (!started)
            {
                Response.ContentType = "text/plain; charset=utf-8";
                Response.Headers.CacheControl = "no-cache";
                started = true;
            }
            await Response.WriteAsync(enumerator.Current, ct);
            await Response.Body.FlushAsync(ct);
        }
    }
}
