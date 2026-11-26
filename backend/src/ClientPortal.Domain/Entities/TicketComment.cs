using ClientPortal.Domain.Common;

namespace ClientPortal.Domain.Entities;

/// <summary>A single message in a support ticket's conversation thread.</summary>
public class TicketComment : BaseEntity
{
    public Guid TicketId { get; set; }

    public SupportTicket? Ticket { get; set; }

    public string AuthorUserId { get; set; } = string.Empty;

    public string Body { get; set; } = string.Empty;
}
