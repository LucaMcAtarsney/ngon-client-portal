namespace ClientPortal.Application.Notifications;

/// <summary>Creates and reads per-user notifications. Writes are best-effort.</summary>
public interface INotificationService
{
    /// <summary>Notifies a single user (no-op if the recipient is the actor).</summary>
    Task NotifyUserAsync(string recipientUserId, string message, string? linkPath, string? actorUserId = null, CancellationToken ct = default);

    /// <summary>Fans out to every consultant except the actor.</summary>
    Task NotifyConsultantsAsync(string message, string? linkPath, string? exceptUserId = null, CancellationToken ct = default);

    Task<IReadOnlyList<NotificationDto>> GetRecentAsync(string userId, int limit = 30, CancellationToken ct = default);

    Task<int> GetUnreadCountAsync(string userId, CancellationToken ct = default);

    Task MarkReadAsync(string userId, Guid id, CancellationToken ct = default);

    Task MarkAllReadAsync(string userId, CancellationToken ct = default);
}
