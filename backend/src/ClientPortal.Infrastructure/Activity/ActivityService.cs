using ClientPortal.Application.Activity;
using ClientPortal.Domain.Entities;
using ClientPortal.Infrastructure.Persistence;
using ClientPortal.Infrastructure.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ClientPortal.Infrastructure.Activity;

public class ActivityService : IActivityService
{
    private readonly AppDbContext _db;
    private readonly ILogger<ActivityService> _logger;

    public ActivityService(AppDbContext db, ILogger<ActivityService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task RecordAsync(string actorUserId, RecordActivity activity, CancellationToken ct = default)
    {
        try
        {
            _db.ActivityEvents.Add(new ActivityEvent
            {
                ActorUserId = actorUserId,
                Action = activity.Action,
                EntityType = activity.EntityType,
                Summary = activity.Summary,
                ClientUserId = activity.ClientUserId,
                LinkPath = activity.LinkPath,
            });
            await _db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            // Auditing must never break the primary action.
            _logger.LogWarning(ex, "Failed to record activity event '{Action} {EntityType}'.",
                activity.Action, activity.EntityType);
        }
    }

    public async Task<IReadOnlyList<ActivityDto>> GetRecentAsync(
        string userId, bool isConsultant, int limit = 50, CancellationToken ct = default)
    {
        var query = _db.ActivityEvents.AsNoTracking();
        if (!isConsultant)
        {
            var visibleIds = await ClientScope.VisibleClientIdsAsync(_db, userId, ct);
            query = query.Where(e => e.ClientUserId != null && visibleIds.Contains(e.ClientUserId));
        }

        var events = (await query.ToListAsync(ct))
            .OrderByDescending(e => e.CreatedAt)
            .Take(Math.Clamp(limit, 1, 200))
            .ToList();

        var actorIds = events.Select(e => e.ActorUserId).Distinct().ToList();
        var names = await _db.Users
            .Where(u => actorIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.DisplayName, ct);

        return events
            .Select(e => new ActivityDto(
                e.Id,
                names.TryGetValue(e.ActorUserId, out var n) ? n : "Unknown user",
                e.Action,
                e.EntityType,
                e.Summary,
                e.LinkPath,
                e.CreatedAt))
            .ToList();
    }
}
