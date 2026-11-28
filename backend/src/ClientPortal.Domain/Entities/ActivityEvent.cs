using ClientPortal.Domain.Common;

namespace ClientPortal.Domain.Entities;

/// <summary>
/// An audit-trail entry: who did what, to which thing, and when. Recorded at the
/// API boundary after a successful mutation. <see cref="ClientUserId"/> scopes
/// visibility — a client only sees events on their own engagements.
/// </summary>
public class ActivityEvent : BaseEntity
{
    public string ActorUserId { get; set; } = string.Empty;

    /// <summary>Short verb, e.g. "created", "updated", "status changed".</summary>
    public string Action { get; set; } = string.Empty;

    /// <summary>The kind of thing acted on, e.g. "Project", "Ticket", "Invoice".</summary>
    public string EntityType { get; set; } = string.Empty;

    /// <summary>Human-readable one-liner, e.g. "raised ticket 'Login fails'".</summary>
    public string Summary { get; set; } = string.Empty;

    /// <summary>Owning client, used for row-level visibility. Null = consultant-only.</summary>
    public string? ClientUserId { get; set; }

    /// <summary>In-app path to the subject, e.g. "/tickets/{id}". Null if none.</summary>
    public string? LinkPath { get; set; }
}
