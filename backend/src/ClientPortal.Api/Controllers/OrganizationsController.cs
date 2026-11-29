using ClientPortal.Application.Common;
using ClientPortal.Application.Organizations;
using ClientPortal.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClientPortal.Api.Controllers;

[Authorize(Roles = Roles.Consultant)]
public class OrganizationsController : ApiControllerBase
{
    private readonly IOrganizationService _organizations;

    public OrganizationsController(IOrganizationService organizations) => _organizations = organizations;

    /// <summary>Lists client organisations (paged, searchable) with contact/project counts.</summary>
    [HttpGet]
    public async Task<ActionResult<PagedResult<OrganizationListItemDto>>> GetAll([FromQuery] ListQuery query) =>
        Ok(await _organizations.GetOrganizationsAsync(query));

    /// <summary>Returns an organisation with its contacts and engagements.</summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<OrganizationDetailDto>> GetById(Guid id)
    {
        var org = await _organizations.GetOrganizationAsync(id);
        return org is null ? NotFound() : Ok(org);
    }

    /// <summary>Creates a client organisation.</summary>
    [HttpPost]
    public async Task<ActionResult<OrganizationListItemDto>> Create(CreateOrganizationRequest request)
    {
        var created = await _organizations.CreateAsync(request);
        await RecordActivityAsync(new()
        {
            Action = "created",
            EntityType = "Organization",
            Summary = $"created organisation '{created.Name}'",
            LinkPath = $"/organizations/{created.Id}",
        });
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }
}
