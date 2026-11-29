using ClientPortal.Application.Common;
using ClientPortal.Application.Projects;
using ClientPortal.Application.Users;
using ClientPortal.Domain.Common;
using ClientPortal.Infrastructure.Identity;
using ClientPortal.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ClientPortal.Infrastructure.Users;

public class ClientService : IClientService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AppDbContext _db;
    private readonly IProjectService _projects;

    public ClientService(UserManager<ApplicationUser> userManager, AppDbContext db, IProjectService projects)
    {
        _userManager = userManager;
        _db = db;
        _projects = projects;
    }

    public async Task<PagedResult<ClientListItemDto>> GetClientsAsync(ListQuery query)
    {
        var clients = await _userManager.GetUsersInRoleAsync(Roles.Client);

        var counts = (await _db.Projects
                .GroupBy(p => p.ClientUserId)
                .Select(g => new { g.Key, Count = g.Count() })
                .ToListAsync())
            .ToDictionary(x => x.Key, x => x.Count);

        IEnumerable<ApplicationUser> filtered = clients;
        if (query.Trimmed is { } search)
            filtered = filtered.Where(u =>
                u.DisplayName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                (u.CompanyName ?? "").Contains(search, StringComparison.OrdinalIgnoreCase) ||
                (u.Email ?? "").Contains(search, StringComparison.OrdinalIgnoreCase));

        var ordered = filtered.OrderBy(u => u.DisplayName).ToList();
        return ordered.ToPagedResult(query, u => ToListItem(u, counts.GetValueOrDefault(u.Id)));
    }

    public async Task<ClientDetailDto?> GetClientAsync(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null || !await _userManager.IsInRoleAsync(user, Roles.Client))
            return null;

        var projects = await _projects.GetProjectsForClientAsync(id);
        return new ClientDetailDto(ToListItem(user, projects.Count), projects);
    }

    public async Task<ClientListItemDto?> CreateClientAsync(CreateClientRequest request)
    {
        if (await _userManager.FindByEmailAsync(request.Email) is not null)
            return null;

        // When added to an organisation, the org's name becomes the contact's company.
        var company = request.CompanyName;
        if (request.OrganizationId is { } orgId)
        {
            var org = await _db.Organizations.FirstOrDefaultAsync(o => o.Id == orgId);
            if (org is not null)
                company = org.Name;
        }

        var user = new ApplicationUser
        {
            UserName = request.Email,
            Email = request.Email,
            EmailConfirmed = true,
            DisplayName = request.DisplayName,
            CompanyName = company,
            OrganizationId = request.OrganizationId,
        };

        var result = await _userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));

        await _userManager.AddToRoleAsync(user, Roles.Client);
        return ToListItem(user, projectCount: 0);
    }

    private static ClientListItemDto ToListItem(ApplicationUser user, int projectCount) =>
        new(user.Id, user.DisplayName, user.CompanyName, user.Email!, projectCount);
}
