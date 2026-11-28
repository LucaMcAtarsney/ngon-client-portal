namespace ClientPortal.Application.Activity;

/// <summary>Records and reads audit-trail events.</summary>
public interface IActivityService
{
    /// <summary>Appends an event performed by the given actor. Best-effort; never throws to the caller.</summary>
    Task RecordAsync(string actorUserId, RecordActivity activity, CancellationToken ct = default);

    /// <summary>Most-recent events, scoped by role (consultants see all).</summary>
    Task<IReadOnlyList<ActivityDto>> GetRecentAsync(string userId, bool isConsultant, int limit = 50, CancellationToken ct = default);
}
