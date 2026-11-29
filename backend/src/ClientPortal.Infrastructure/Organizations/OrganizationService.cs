using ClientPortal.Application.Common;
using ClientPortal.Application.Organizations;
using ClientPortal.Application.Projects;
using ClientPortal.Application.Users;
using ClientPortal.Domain.Entities;
using ClientPortal.Infrastructure.Identity;
using ClientPortal.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ClientPortal.Infrastructure.Organizations;

public class OrganizationService : IOrganizationService
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IProjectService _projects;

    public OrganizationService(AppDbContext db, UserManager<ApplicationUser> userManager, IProjectService projects)
    {
        _db = db;
        _userManager = userManager;
        _projects = projects;
    }

    public async Task<PagedResult<OrganizationListItemDto>> GetOrganizationsAsync(ListQuery query)
    {
        var orgsQuery = _db.Organizations.AsNoTracking().AsQueryable();
        if (query.Trimmed is { } search)
            orgsQuery = orgsQuery.Where(o => EF.Functions.Like(o.Name, $"%{search}%"));

        var orgs = (await orgsQuery.ToListAsync())
            .OrderBy(o => o.Name)
            .ToList();

        var contacts = await _db.Users
            .Where(u => u.OrganizationId != null)
            .Select(u => new { u.Id, u.OrganizationId })
            .ToListAsync();

        var projectOwners = await _db.Projects.Select(p => p.ClientUserId).ToListAsync();
        var ownerCounts = projectOwners.GroupBy(x => x).ToDictionary(g => g.Key, g => g.Count());

        OrganizationListItemDto ToItem(Organization o)
        {
            var memberIds = contacts.Where(c => c.OrganizationId == o.Id).Select(c => c.Id).ToList();
            var projectCount = memberIds.Sum(id => ownerCounts.GetValueOrDefault(id));
            return new OrganizationListItemDto(o.Id, o.Name, memberIds.Count, projectCount);
        }

        return orgs.ToPagedResult(query, ToItem);
    }

    public async Task<OrganizationDetailDto?> GetOrganizationAsync(Guid id)
    {
        var org = await _db.Organizations.AsNoTracking().FirstOrDefaultAsync(o => o.Id == id);
        if (org is null)
            return null;

        var members = await _db.Users
            .Where(u => u.OrganizationId == id)
            .ToListAsync();

        var contacts = new List<ClientListItemDto>();
        var projects = new List<ProjectDto>();
        foreach (var m in members.OrderBy(u => u.DisplayName))
        {
            var forContact = await _projects.GetProjectsForClientAsync(m.Id);
            contacts.Add(new ClientListItemDto(m.Id, m.DisplayName, m.CompanyName, m.Email!, forContact.Count));
            projects.AddRange(forContact);
        }

        var item = new OrganizationListItemDto(org.Id, org.Name, members.Count, projects.Count);
        return new OrganizationDetailDto(item, contacts, projects.OrderByDescending(p => p.CreatedAt).ToList());
    }

    public async Task<OrganizationListItemDto> CreateAsync(CreateOrganizationRequest request)
    {
        var org = new Organization { Name = request.Name };
        _db.Organizations.Add(org);
        await _db.SaveChangesAsync();
        return new OrganizationListItemDto(org.Id, org.Name, 0, 0);
    }
}
