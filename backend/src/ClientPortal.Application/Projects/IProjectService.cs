using ClientPortal.Application.Common;

namespace ClientPortal.Application.Projects;

/// <summary>
/// Application service for client engagements. Callers pass the acting user's id
/// and whether they are a consultant; clients are scoped to their own projects.
/// </summary>
public interface IProjectService
{
    Task<PagedResult<ProjectDto>> GetProjectsAsync(string userId, bool isConsultant, ListQuery query);

    /// <summary>All engagements owned by a given client (consultant-facing).</summary>
    Task<IReadOnlyList<ProjectDto>> GetProjectsForClientAsync(string clientUserId);

    Task<ProjectDto?> GetProjectAsync(Guid id, string userId, bool isConsultant);

    Task<ProjectDto> CreateAsync(CreateProjectRequest request);

    /// <summary>Returns the updated project, or null if it does not exist.</summary>
    Task<ProjectDto?> UpdateAsync(Guid id, UpdateProjectRequest request);
}
