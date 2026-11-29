using ClientPortal.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ClientPortal.Infrastructure.Users;

/// <summary>
/// Resolves which client accounts a given user can see. Organisations are a
/// visibility layer: a contact sees data owned by any contact in their
/// organisation. A user with no organisation sees only their own.
/// </summary>
public static class ClientScope
{
    public static async Task<IReadOnlyList<string>> VisibleClientIdsAsync(
        AppDbContext db, string userId, CancellationToken ct = default)
    {
        var organizationId = await db.Users
            .Where(u => u.Id == userId)
            .Select(u => u.OrganizationId)
            .FirstOrDefaultAsync(ct);

        if (organizationId is null)
            return new[] { userId };

        return await db.Users
            .Where(u => u.OrganizationId == organizationId)
            .Select(u => u.Id)
            .ToListAsync(ct);
    }

    /// <summary>Whether the acting user may see data owned by <paramref name="ownerClientId"/>.</summary>
    public static async Task<bool> CanAccessAsync(
        AppDbContext db, string ownerClientId, string userId, bool isConsultant, CancellationToken ct = default)
    {
        if (isConsultant)
            return true;

        var visible = await VisibleClientIdsAsync(db, userId, ct);
        return visible.Contains(ownerClientId);
    }
}
