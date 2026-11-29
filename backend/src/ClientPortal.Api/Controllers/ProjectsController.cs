using ClientPortal.Application.Common;
using ClientPortal.Application.Projects;
using ClientPortal.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClientPortal.Api.Controllers;

[Authorize]
public class ProjectsController : ApiControllerBase
{
    private readonly IProjectService _projects;

    public ProjectsController(IProjectService projects) => _projects = projects;

    /// <summary>Lists engagements (paged, searchable, status-filterable).</summary>
    [HttpGet]
    public async Task<ActionResult<PagedResult<ProjectDto>>> GetAll([FromQuery] ListQuery query) =>
        Ok(await _projects.GetProjectsAsync(CurrentUserId, IsConsultant, query));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ProjectDto>> GetById(Guid id)
    {
        var project = await _projects.GetProjectAsync(id, CurrentUserId, IsConsultant);
        return project is null ? NotFound() : Ok(project);
    }

    /// <summary>Creates a new engagement for a client. Consultants only.</summary>
    [Authorize(Roles = Roles.Consultant)]
    [HttpPost]
    public async Task<ActionResult<ProjectDto>> Create(CreateProjectRequest request)
    {
        var created = await _projects.CreateAsync(request);
        await RecordActivityAsync(new()
        {
            Action = "created",
            EntityType = "Project",
            Summary = $"created project '{created.Name}'",
            ClientUserId = created.ClientUserId,
            LinkPath = $"/projects/{created.Id}",
        });
        await Notifications.NotifyUserAsync(created.ClientUserId,
            $"New engagement: '{created.Name}'", $"/projects/{created.Id}", CurrentUserId);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>Updates engagement details and status. Consultants only.</summary>
    [Authorize(Roles = Roles.Consultant)]
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ProjectDto>> Update(Guid id, UpdateProjectRequest request)
    {
        var updated = await _projects.UpdateAsync(id, request);
        if (updated is null)
            return NotFound();

        await RecordActivityAsync(new()
        {
            Action = "updated",
            EntityType = "Project",
            Summary = $"updated project '{updated.Name}' ({updated.Status.ToLowerInvariant()})",
            ClientUserId = updated.ClientUserId,
            LinkPath = $"/projects/{updated.Id}",
        });
        return Ok(updated);
    }
}
