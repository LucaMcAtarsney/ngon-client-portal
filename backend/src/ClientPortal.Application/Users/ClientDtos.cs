using System.ComponentModel.DataAnnotations;
using ClientPortal.Application.Projects;

namespace ClientPortal.Application.Users;

/// <summary>A client account as shown in the consultant's client directory.</summary>
public record ClientListItemDto(
    string Id,
    string DisplayName,
    string? CompanyName,
    string Email,
    int ProjectCount);

/// <summary>A client account with the engagements belonging to it.</summary>
public record ClientDetailDto(ClientListItemDto Client, IReadOnlyList<ProjectDto> Projects);

public record CreateClientRequest
{
    [Required, EmailAddress, MaxLength(256)]
    public string Email { get; init; } = string.Empty;

    [Required, MaxLength(100)]
    public string DisplayName { get; init; } = string.Empty;

    [MaxLength(200)]
    public string? CompanyName { get; init; }

    /// <summary>Organisation to add this contact to. The org's name becomes their company.</summary>
    public Guid? OrganizationId { get; init; }

    [Required, MinLength(8), MaxLength(128)]
    public string Password { get; init; } = string.Empty;
}
