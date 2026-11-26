namespace ClientPortal.Domain.Common;

/// <summary>
/// Canonical role names used for authorization across the portal.
/// Kept in the domain so the same constants drive seeding, policies and claims.
/// </summary>
public static class Roles
{
    /// <summary>A customer who can view their own engagements and raise tickets.</summary>
    public const string Client = "Client";

    /// <summary>An internal consultant who manages delivery across clients.</summary>
    public const string Consultant = "Consultant";

    public static readonly IReadOnlyList<string> All = new[] { Client, Consultant };
}
