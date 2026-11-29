using ClientPortal.Application.Common;
using ClientPortal.Application.Projects;
using ClientPortal.Domain.Entities;
using ClientPortal.Domain.Enums;
using ClientPortal.Infrastructure.Persistence;
using ClientPortal.Infrastructure.Users;
using Microsoft.EntityFrameworkCore;

namespace ClientPortal.Infrastructure.Projects;

public class ProjectService : IProjectService
{
    private readonly AppDbContext _db;

    public ProjectService(AppDbContext db) => _db = db;

    public async Task<PagedResult<ProjectDto>> GetProjectsAsync(string userId, bool isConsultant, ListQuery query)
    {
        var q = _db.Projects
            .Include(p => p.Documents)
            .Include(p => p.Tickets)
            .AsQueryable();

        if (!isConsultant)
        {
            var visibleIds = await ClientScope.VisibleClientIdsAsync(_db, userId);
            q = q.Where(p => visibleIds.Contains(p.ClientUserId));
        }

        if (query.Trimmed is { } search)
            q = q.Where(p => EF.Functions.Like(p.Name, $"%{search}%"));

        if (Enum.TryParse<ProjectStatus>(query.Status, ignoreCase: true, out var status))
            q = q.Where(p => p.Status == status);

        // Order + page in memory: SQLite cannot ORDER BY a DateTimeOffset, and
        // volumes are small. Azure SQL would push ordering + paging into the query.
        var projects = (await q.ToListAsync())
            .OrderByDescending(p => p.CreatedAt)
            .ToList();

        var names = await GetClientNamesAsync(projects.Select(p => p.ClientUserId));
        return projects.ToPagedResult(query, p => Map(p, Lookup(names, p.ClientUserId)));
    }

    public async Task<IReadOnlyList<ProjectDto>> GetProjectsForClientAsync(string clientUserId)
    {
        var projects = (await _db.Projects
                .Include(p => p.Documents)
                .Include(p => p.Tickets)
                .Where(p => p.ClientUserId == clientUserId)
                .ToListAsync())
            .OrderByDescending(p => p.CreatedAt)
            .ToList();

        var names = await GetClientNamesAsync(new[] { clientUserId });
        return projects.Select(p => Map(p, Lookup(names, clientUserId))).ToList();
    }

    public async Task<ProjectDto?> GetProjectAsync(Guid id, string userId, bool isConsultant)
    {
        var project = await _db.Projects
            .Include(p => p.Documents)
            .Include(p => p.Tickets)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (project is null || !await ClientScope.CanAccessAsync(_db, project.ClientUserId, userId, isConsultant))
            return null;

        var names = await GetClientNamesAsync(new[] { project.ClientUserId });
        return Map(project, Lookup(names, project.ClientUserId));
    }

    public async Task<ProjectDto> CreateAsync(CreateProjectRequest request)
    {
        var project = new Project
        {
            Name = request.Name,
            Description = request.Description,
            ClientUserId = request.ClientUserId,
            StartDate = request.StartDate,
            TargetEndDate = request.TargetEndDate,
            Status = ProjectStatus.Planning
        };

        _db.Projects.Add(project);
        await _db.SaveChangesAsync();

        var names = await GetClientNamesAsync(new[] { project.ClientUserId });
        return Map(project, Lookup(names, project.ClientUserId));
    }

    public async Task<ProjectDto?> UpdateAsync(Guid id, UpdateProjectRequest request)
    {
        var project = await _db.Projects
            .Include(p => p.Documents)
            .Include(p => p.Tickets)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (project is null)
            return null;

        if (!Enum.TryParse<ProjectStatus>(request.Status, ignoreCase: true, out var status))
            throw new ArgumentException($"Unknown project status '{request.Status}'.");

        project.Name = request.Name;
        project.Description = request.Description;
        project.Status = status;
        project.TargetEndDate = request.TargetEndDate;

        await _db.SaveChangesAsync();

        var names = await GetClientNamesAsync(new[] { project.ClientUserId });
        return Map(project, Lookup(names, project.ClientUserId));
    }

    private async Task<Dictionary<string, string>> GetClientNamesAsync(IEnumerable<string> userIds)
    {
        var ids = userIds.Distinct().ToList();
        return await _db.Users
            .Where(u => ids.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.DisplayName);
    }

    private static string Lookup(IReadOnlyDictionary<string, string> names, string userId) =>
        names.TryGetValue(userId, out var name) ? name : "Unknown client";

    private static ProjectDto Map(Project p, string clientName) => new(
        p.Id,
        p.Name,
        p.Description,
        p.Status.ToString(),
        p.ClientUserId,
        clientName,
        p.StartDate,
        p.TargetEndDate,
        p.CreatedAt,
        p.Documents.Count,
        p.Tickets.Count(t => t.Status is TicketStatus.Open or TicketStatus.InProgress));
}
