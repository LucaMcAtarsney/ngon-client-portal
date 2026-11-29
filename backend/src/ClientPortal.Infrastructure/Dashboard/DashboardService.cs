using ClientPortal.Application.Dashboard;
using ClientPortal.Domain.Enums;
using ClientPortal.Infrastructure.Persistence;
using ClientPortal.Infrastructure.Users;
using Microsoft.EntityFrameworkCore;

namespace ClientPortal.Infrastructure.Dashboard;

public class DashboardService : IDashboardService
{
    private const int RecentTicketLimit = 5;

    private readonly AppDbContext _db;

    public DashboardService(AppDbContext db) => _db = db;

    public async Task<DashboardSummaryDto> GetSummaryAsync(string userId, bool isConsultant)
    {
        var projects = _db.Projects.AsQueryable();
        var tickets = _db.SupportTickets.Include(t => t.Project).AsQueryable();
        var documents = _db.Documents.AsQueryable();

        if (!isConsultant)
        {
            var visibleIds = await ClientScope.VisibleClientIdsAsync(_db, userId);
            projects = projects.Where(p => visibleIds.Contains(p.ClientUserId));
            tickets = tickets.Where(t => visibleIds.Contains(t.Project!.ClientUserId));
            documents = documents.Where(d => visibleIds.Contains(d.Project!.ClientUserId));
        }

        var projectList = await projects.ToListAsync();
        var ticketList = await tickets.ToListAsync();
        var documentCount = await documents.CountAsync();

        var byStatus = projectList
            .GroupBy(p => p.Status)
            .OrderBy(g => g.Key)
            .Select(g => new ProjectStatusCount(g.Key.ToString(), g.Count()))
            .ToList();

        var openTickets = ticketList.Count(t => t.Status is TicketStatus.Open or TicketStatus.InProgress);

        var recent = ticketList
            .OrderByDescending(t => t.UpdatedAt)
            .Take(RecentTicketLimit)
            .Select(t => new RecentTicketDto(
                t.Id,
                t.Title,
                t.Status.ToString(),
                t.Priority.ToString(),
                t.Project?.Name ?? string.Empty,
                t.UpdatedAt))
            .ToList();

        return new DashboardSummaryDto(
            TotalProjects: projectList.Count,
            ActiveProjects: projectList.Count(p => p.Status == ProjectStatus.Active),
            OpenTickets: openTickets,
            TotalDocuments: documentCount,
            ProjectsByStatus: byStatus,
            RecentTickets: recent);
    }
}
