using ClientPortal.Application.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClientPortal.Api.Controllers;

[Authorize]
public class NotificationsController : ApiControllerBase
{
    private readonly INotificationService _notifications;

    public NotificationsController(INotificationService notifications) => _notifications = notifications;

    /// <summary>Recent notifications for the signed-in user.</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<NotificationDto>>> GetRecent([FromQuery] int limit = 30) =>
        Ok(await _notifications.GetRecentAsync(CurrentUserId, limit));

    /// <summary>Count of unread notifications (for the badge).</summary>
    [HttpGet("unread-count")]
    public async Task<ActionResult<object>> UnreadCount() =>
        Ok(new { count = await _notifications.GetUnreadCountAsync(CurrentUserId) });

    [HttpPost("{id:guid}/read")]
    public async Task<IActionResult> MarkRead(Guid id)
    {
        await _notifications.MarkReadAsync(CurrentUserId, id);
        return NoContent();
    }

    [HttpPost("read-all")]
    public async Task<IActionResult> MarkAllRead()
    {
        await _notifications.MarkAllReadAsync(CurrentUserId);
        return NoContent();
    }
}
