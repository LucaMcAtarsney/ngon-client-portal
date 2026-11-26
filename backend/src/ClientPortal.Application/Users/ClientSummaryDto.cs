namespace ClientPortal.Application.Users;

/// <summary>Lightweight projection of a client account for selection lists.</summary>
public record ClientSummaryDto(string Id, string DisplayName, string? CompanyName, string Email);
