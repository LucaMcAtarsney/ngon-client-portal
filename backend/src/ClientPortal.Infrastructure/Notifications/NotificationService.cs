using ClientPortal.Application.Notifications;
using ClientPortal.Domain.Common;
using ClientPortal.Domain.Entities;
using ClientPortal.Infrastructure.Identity;
using ClientPortal.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ClientPortal.Infrastructure.Notifications;

public class NotificationService : INotificationService
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(AppDbContext db, UserManager<ApplicationUser> userManager, ILogger<NotificationService> logger)
    {
        _db = db;
        _userManager = userManager;
        _logger = logger;
    }

    public async Task NotifyUserAsync(
        string recipientUserId, string message, string? linkPath, string? actorUserId = null, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(recipientUserId) || recipientUserId == actorUserId)
            return;

        await AddAsync(new[] { recipientUserId }, message, linkPath, ct);
    }

    public async Task NotifyConsultantsAsync(
        string message, string? linkPath, string? exceptUserId = null, CancellationToken ct = default)
    {
        var consultants = await _userManager.GetUsersInRoleAsync(Roles.Consultant);
        var recipients = consultants
            .Select(c => c.Id)
            .Where(id => id != exceptUserId)
            .ToList();

        await AddAsync(recipients, message, linkPath, ct);
    }

    public async Task<IReadOnlyList<NotificationDto>> GetRecentAsync(string userId, int limit = 30, CancellationToken ct = default)
    {
        var items = (await _db.Notifications
                .AsNoTracking()
                .Where(n => n.RecipientUserId == userId)
                .ToListAsync(ct))
            .OrderByDescending(n => n.CreatedAt)
            .Take(Math.Clamp(limit, 1, 100))
            .ToList();

        return items
            .Select(n => new NotificationDto(n.Id, n.Message, n.LinkPath, n.IsRead, n.CreatedAt))
            .ToList();
    }

    public Task<int> GetUnreadCountAsync(string userId, CancellationToken ct = default) =>
        _db.Notifications.CountAsync(n => n.RecipientUserId == userId && !n.IsRead, ct);

    public async Task MarkReadAsync(string userId, Guid id, CancellationToken ct = default)
    {
        var item = await _db.Notifications.FirstOrDefaultAsync(n => n.Id == id && n.RecipientUserId == userId, ct);
        if (item is { IsRead: false })
        {
            item.IsRead = true;
            await _db.SaveChangesAsync(ct);
        }
    }

    public async Task MarkAllReadAsync(string userId, CancellationToken ct = default)
    {
        var unread = await _db.Notifications
            .Where(n => n.RecipientUserId == userId && !n.IsRead)
            .ToListAsync(ct);

        foreach (var n in unread)
            n.IsRead = true;

        if (unread.Count > 0)
            await _db.SaveChangesAsync(ct);
    }

    private async Task AddAsync(IReadOnlyCollection<string> recipients, string message, string? linkPath, CancellationToken ct)
    {
        if (recipients.Count == 0)
            return;

        try
        {
            foreach (var recipient in recipients)
            {
                _db.Notifications.Add(new Notification
                {
                    RecipientUserId = recipient,
                    Message = message,
                    LinkPath = linkPath,
                });
            }
            await _db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to create notification(s): {Message}", message);
        }
    }
}
