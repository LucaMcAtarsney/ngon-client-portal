using ClientPortal.Application.Common;
using ClientPortal.Application.Invoices;
using ClientPortal.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClientPortal.Api.Controllers;

[Authorize]
public class InvoicesController : ApiControllerBase
{
    private readonly IInvoiceService _invoices;

    public InvoicesController(IInvoiceService invoices) => _invoices = invoices;

    /// <summary>Lists invoices (paged, searchable, status-filterable). Role-scoped.</summary>
    [HttpGet]
    public async Task<ActionResult<PagedResult<InvoiceDto>>> GetAll([FromQuery] ListQuery query) =>
        Ok(await _invoices.GetInvoicesAsync(CurrentUserId, IsConsultant, query));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<InvoiceDetailDto>> GetById(Guid id)
    {
        var invoice = await _invoices.GetInvoiceAsync(id, CurrentUserId, IsConsultant);
        return invoice is null ? NotFound() : Ok(invoice);
    }

    /// <summary>Raises a draft invoice against an engagement. Consultants only.</summary>
    [Authorize(Roles = Roles.Consultant)]
    [HttpPost]
    public async Task<ActionResult<InvoiceDto>> Create(CreateInvoiceRequest request)
    {
        var created = await _invoices.CreateAsync(request);
        if (created is null)
            return NotFound(new { message = "Project not found." });

        await RecordActivityAsync(new()
        {
            Action = "created",
            EntityType = "Invoice",
            Summary = $"raised invoice {created.Number}",
            ClientUserId = created.ClientUserId,
            LinkPath = $"/invoices/{created.Id}",
        });
        await Notifications.NotifyUserAsync(created.ClientUserId,
            $"New invoice {created.Number}", $"/invoices/{created.Id}", CurrentUserId);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>Transitions an invoice's status. Consultants only.</summary>
    [Authorize(Roles = Roles.Consultant)]
    [HttpPut("{id:guid}/status")]
    public async Task<ActionResult<InvoiceDto>> UpdateStatus(Guid id, UpdateInvoiceStatusRequest request)
    {
        var updated = await _invoices.UpdateStatusAsync(id, request.Status);
        if (updated is null)
            return NotFound();

        await RecordActivityAsync(new()
        {
            Action = "status changed",
            EntityType = "Invoice",
            Summary = $"marked invoice {updated.Number} {updated.Status.ToLowerInvariant()}",
            ClientUserId = updated.ClientUserId,
            LinkPath = $"/invoices/{updated.Id}",
        });
        await Notifications.NotifyUserAsync(updated.ClientUserId,
            $"Invoice {updated.Number} marked {updated.Status.ToLowerInvariant()}", $"/invoices/{updated.Id}", CurrentUserId);
        return Ok(updated);
    }
}
