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

    /// <summary>Lists engagements. Consultants see all; clients see only their own.</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProjectDto>>> GetAll() =>
        Ok(await _projects.GetProjectsAsync(CurrentUserId, IsConsultant));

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
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>Updates engagement details and status. Consultants only.</summary>
    [Authorize(Roles = Roles.Consultant)]
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ProjectDto>> Update(Guid id, UpdateProjectRequest request)
    {
        var updated = await _projects.UpdateAsync(id, request);
        return updated is null ? NotFound() : Ok(updated);
    }
}
