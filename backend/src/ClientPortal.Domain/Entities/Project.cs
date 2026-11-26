using ClientPortal.Domain.Common;
using ClientPortal.Domain.Enums;

namespace ClientPortal.Domain.Entities;

/// <summary>
/// A client engagement. Owned by a single client user and worked on by
/// consultants. Acts as the aggregate root for documents and support tickets.
/// </summary>
public class Project : BaseEntity
{
    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public ProjectStatus Status { get; set; } = ProjectStatus.Planning;

    /// <summary>Identity id of the client user who owns this engagement.</summary>
    public string ClientUserId { get; set; } = string.Empty;

    public DateOnly StartDate { get; set; }

    public DateOnly? TargetEndDate { get; set; }

    public ICollection<Document> Documents { get; set; } = new List<Document>();

    public ICollection<SupportTicket> Tickets { get; set; } = new List<SupportTicket>();
}
