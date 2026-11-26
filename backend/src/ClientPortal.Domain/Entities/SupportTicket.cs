using ClientPortal.Domain.Common;
using ClientPortal.Domain.Enums;

namespace ClientPortal.Domain.Entities;

/// <summary>
/// A support request raised against an engagement. Carries a status/priority
/// workflow and a thread of comments between the client and consultants.
/// </summary>
public class SupportTicket : BaseEntity
{
    public Guid ProjectId { get; set; }

    public Project? Project { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public TicketStatus Status { get; set; } = TicketStatus.Open;

    public TicketPriority Priority { get; set; } = TicketPriority.Medium;

    public string CreatedByUserId { get; set; } = string.Empty;

    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<TicketComment> Comments { get; set; } = new List<TicketComment>();
}
