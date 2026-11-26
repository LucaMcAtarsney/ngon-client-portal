namespace ClientPortal.Application.Projects;

/// <summary>
/// Application service for client engagements. Callers pass the acting user's id
/// and whether they are a consultant; clients are scoped to their own projects.
/// </summary>
public interface IProjectService
{
    Task<IReadOnlyList<ProjectDto>> GetProjectsAsync(string userId, bool isConsultant);

    Task<ProjectDto?> GetProjectAsync(Guid id, string userId, bool isConsultant);

    Task<ProjectDto> CreateAsync(CreateProjectRequest request);

    /// <summary>Returns the updated project, or null if it does not exist.</summary>
    Task<ProjectDto?> UpdateAsync(Guid id, UpdateProjectRequest request);
}
