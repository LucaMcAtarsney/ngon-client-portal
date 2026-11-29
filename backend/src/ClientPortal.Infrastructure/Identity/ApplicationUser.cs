using Microsoft.AspNetCore.Identity;

namespace ClientPortal.Infrastructure.Identity;

/// <summary>
/// Application user backed by ASP.NET Core Identity. Extends the framework user
/// with the display and company fields the portal needs for client accounts.
/// </summary>
public class ApplicationUser : IdentityUser
{
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>Client's organisation name. Null/empty for internal consultants.</summary>
    public string? CompanyName { get; set; }

    /// <summary>The organisation this client contact belongs to, if any.</summary>
    public Guid? OrganizationId { get; set; }
}
