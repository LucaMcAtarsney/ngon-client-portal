using ClientPortal.Application.Common;
using ClientPortal.Application.Tickets;
using ClientPortal.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClientPortal.Api.Controllers;

[Authorize]
public class TicketsController : ApiControllerBase
{
    private readonly ITicketService _tickets;

    public TicketsController(ITicketService tickets) => _tickets = tickets;

    /// <summary>Lists tickets (paged, searchable, status-filterable), optionally by project.</summary>
    [HttpGet]
    public async Task<ActionResult<PagedResult<TicketDto>>> GetAll([FromQuery] ListQuery query, [FromQuery] Guid? projectId) =>
        Ok(await _tickets.GetTicketsAsync(CurrentUserId, IsConsultant, query, projectId));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<TicketDetailDto>> GetById(Guid id)
    {
        var ticket = await _tickets.GetTicketAsync(id, CurrentUserId, IsConsultant);
        return ticket is null ? NotFound() : Ok(ticket);
    }

    /// <summary>Raises a ticket against an accessible project.</summary>
    [HttpPost]
    public async Task<ActionResult<TicketDto>> Create(CreateTicketRequest request)
    {
        var created = await _tickets.CreateAsync(request, CurrentUserId, IsConsultant);
        if (created is null)
            return NotFound(new { message = "Project not found or not accessible." });

        await RecordActivityAsync(new()
        {
            Action = "created",
            EntityType = "Ticket",
            Summary = $"raised ticket '{created.Title}'",
            ClientUserId = created.ClientUserId,
            LinkPath = $"/tickets/{created.Id}",
        });
        await Notifications.NotifyConsultantsAsync(
            $"New ticket: '{created.Title}'", $"/tickets/{created.Id}", exceptUserId: CurrentUserId);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>Transitions a ticket's status. Consultants only.</summary>
    [Authorize(Roles = Roles.Consultant)]
    [HttpPut("{id:guid}/status")]
    public async Task<ActionResult<TicketDto>> UpdateStatus(Guid id, UpdateTicketStatusRequest request)
    {
        var updated = await _tickets.UpdateStatusAsync(id, request.Status, CurrentUserId, IsConsultant);
        if (updated is null)
            return NotFound();

        await RecordActivityAsync(new()
        {
            Action = "status changed",
            EntityType = "Ticket",
            Summary = $"moved ticket '{updated.Title}' to {updated.Status.ToLowerInvariant()}",
            ClientUserId = updated.ClientUserId,
            LinkPath = $"/tickets/{updated.Id}",
        });
        await Notifications.NotifyUserAsync(updated.ClientUserId,
            $"Ticket '{updated.Title}' is now {updated.Status.ToLowerInvariant()}", $"/tickets/{updated.Id}", CurrentUserId);
        return Ok(updated);
    }

    /// <summary>Adds a comment to an accessible ticket.</summary>
    [HttpPost("{id:guid}/comments")]
    public async Task<ActionResult<CommentDto>> AddComment(Guid id, AddCommentRequest request)
    {
        var comment = await _tickets.AddCommentAsync(id, request.Body, CurrentUserId, IsConsultant);
        if (comment is null)
            return NotFound();

        // Notify the other party of the new reply.
        var detail = await _tickets.GetTicketAsync(id, CurrentUserId, IsConsultant);
        if (detail is not null)
        {
            var link = $"/tickets/{id}";
            var message = $"New reply on '{detail.Ticket.Title}'";
            if (IsConsultant)
                await Notifications.NotifyUserAsync(detail.Ticket.ClientUserId, message, link, CurrentUserId);
            else
                await Notifications.NotifyConsultantsAsync(message, link, exceptUserId: CurrentUserId);
        }

        return Ok(comment);
    }
}
