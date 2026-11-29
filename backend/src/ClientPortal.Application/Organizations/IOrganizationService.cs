using ClientPortal.Application.Common;

namespace ClientPortal.Application.Organizations;

/// <summary>Consultant-facing management of client organisations (companies).</summary>
public interface IOrganizationService
{
    Task<PagedResult<OrganizationListItemDto>> GetOrganizationsAsync(ListQuery query);

    /// <summary>An organisation with its contacts and engagements, or null if unknown.</summary>
    Task<OrganizationDetailDto?> GetOrganizationAsync(Guid id);

    Task<OrganizationListItemDto> CreateAsync(CreateOrganizationRequest request);
}
