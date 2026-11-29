using System.ComponentModel.DataAnnotations;
using ClientPortal.Application.Projects;
using ClientPortal.Application.Users;

namespace ClientPortal.Application.Organizations;

public record OrganizationListItemDto(Guid Id, string Name, int ContactCount, int ProjectCount);

public record OrganizationDetailDto(
    OrganizationListItemDto Organization,
    IReadOnlyList<ClientListItemDto> Contacts,
    IReadOnlyList<ProjectDto> Projects);

public record CreateOrganizationRequest
{
    [Required, MaxLength(200)]
    public string Name { get; init; } = string.Empty;
}
