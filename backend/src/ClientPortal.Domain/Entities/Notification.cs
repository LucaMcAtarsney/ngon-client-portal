using ClientPortal.Domain.Common;

namespace ClientPortal.Domain.Entities;

/// <summary>A per-user alert, e.g. "New reply on your ticket". Created when
/// something relevant happens to the recipient.</summary>
public class Notification : BaseEntity
{
    public string RecipientUserId { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;

    /// <summary>In-app path the notification links to, e.g. "/tickets/{id}".</summary>
    public string? LinkPath { get; set; }

    public bool IsRead { get; set; }
}
