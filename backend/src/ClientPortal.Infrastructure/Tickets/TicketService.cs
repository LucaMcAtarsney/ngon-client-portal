using ClientPortal.Application.Common;
using ClientPortal.Application.Tickets;
using ClientPortal.Domain.Entities;
using ClientPortal.Domain.Enums;
using ClientPortal.Infrastructure.Persistence;
using ClientPortal.Infrastructure.Users;
using Microsoft.EntityFrameworkCore;

namespace ClientPortal.Infrastructure.Tickets;

public class TicketService : ITicketService
{
    private readonly AppDbContext _db;

    public TicketService(AppDbContext db) => _db = db;

    public async Task<PagedResult<TicketDto>> GetTicketsAsync(
        string userId, bool isConsultant, ListQuery query, Guid? projectId = null)
    {
        var q = _db.SupportTickets
            .Include(t => t.Project)
            .Include(t => t.Comments)
            .AsQueryable();

        if (!isConsultant)
        {
            var visibleIds = await ClientScope.VisibleClientIdsAsync(_db, userId);
            q = q.Where(t => visibleIds.Contains(t.Project!.ClientUserId));
        }

        if (projectId is { } pid)
            q = q.Where(t => t.ProjectId == pid);

        if (query.Trimmed is { } search)
            q = q.Where(t => EF.Functions.Like(t.Title, $"%{search}%"));

        if (Enum.TryParse<TicketStatus>(query.Status, ignoreCase: true, out var status))
            q = q.Where(t => t.Status == status);

        var tickets = (await q.ToListAsync())
            .OrderByDescending(t => t.UpdatedAt)
            .ToList();

        var names = await ResolveNamesAsync(tickets.Select(t => t.CreatedByUserId));
        return tickets.ToPagedResult(query, t => MapTicket(t, names));
    }

    public async Task<TicketDetailDto?> GetTicketAsync(Guid id, string userId, bool isConsultant)
    {
        var ticket = await LoadAccessibleAsync(id, userId, isConsultant);
        if (ticket is null)
            return null;

        var userIds = ticket.Comments.Select(c => c.AuthorUserId).Append(ticket.CreatedByUserId);
        var names = await ResolveNamesAsync(userIds);

        var comments = ticket.Comments
            .OrderBy(c => c.CreatedAt)
            .Select(c => new CommentDto(c.Id, c.AuthorUserId, NameFor(names, c.AuthorUserId), c.Body, c.CreatedAt))
            .ToList();

        return new TicketDetailDto(MapTicket(ticket, names), comments);
    }

    public async Task<TicketDto?> CreateAsync(CreateTicketRequest request, string userId, bool isConsultant)
    {
        var project = await _db.Projects.FirstOrDefaultAsync(p => p.Id == request.ProjectId);
        if (project is null || !await ClientScope.CanAccessAsync(_db, project.ClientUserId, userId, isConsultant))
            return null;

        if (!Enum.TryParse<TicketPriority>(request.Priority, ignoreCase: true, out var priority))
            throw new ArgumentException($"Unknown ticket priority '{request.Priority}'.");

        var ticket = new SupportTicket
        {
            ProjectId = request.ProjectId,
            Title = request.Title,
            Description = request.Description,
            Priority = priority,
            Status = TicketStatus.Open,
            CreatedByUserId = userId,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        ticket.Project = project;

        _db.SupportTickets.Add(ticket);
        await _db.SaveChangesAsync();

        var names = await ResolveNamesAsync(new[] { userId });
        return MapTicket(ticket, names);
    }

    public async Task<TicketDto?> UpdateStatusAsync(Guid id, string status, string userId, bool isConsultant)
    {
        var ticket = await LoadAccessibleAsync(id, userId, isConsultant);
        if (ticket is null)
            return null;

        if (!Enum.TryParse<TicketStatus>(status, ignoreCase: true, out var parsed))
            throw new ArgumentException($"Unknown ticket status '{status}'.");

        ticket.Status = parsed;
        ticket.UpdatedAt = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync();

        var names = await ResolveNamesAsync(new[] { ticket.CreatedByUserId });
        return MapTicket(ticket, names);
    }

    public async Task<CommentDto?> AddCommentAsync(Guid id, string body, string userId, bool isConsultant)
    {
        var ticket = await LoadAccessibleAsync(id, userId, isConsultant);
        if (ticket is null)
            return null;

        var comment = new TicketComment
        {
            TicketId = id,
            AuthorUserId = userId,
            Body = body
        };

        _db.TicketComments.Add(comment);
        ticket.UpdatedAt = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync();

        var names = await ResolveNamesAsync(new[] { userId });
        return new CommentDto(comment.Id, userId, NameFor(names, userId), comment.Body, comment.CreatedAt);
    }

    private async Task<SupportTicket?> LoadAccessibleAsync(Guid id, string userId, bool isConsultant)
    {
        var ticket = await _db.SupportTickets
            .Include(t => t.Project)
            .Include(t => t.Comments)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (ticket is null || !await ClientScope.CanAccessAsync(_db, ticket.Project!.ClientUserId, userId, isConsultant))
            return null;

        return ticket;
    }

    private async Task<Dictionary<string, string>> ResolveNamesAsync(IEnumerable<string> userIds)
    {
        var ids = userIds.Distinct().ToList();
        return await _db.Users
            .Where(u => ids.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.DisplayName);
    }

    private static string NameFor(IReadOnlyDictionary<string, string> names, string userId) =>
        names.TryGetValue(userId, out var name) ? name : "Unknown user";

    private static TicketDto MapTicket(SupportTicket t, IReadOnlyDictionary<string, string> names) => new(
        t.Id,
        t.ProjectId,
        t.Project?.Name ?? string.Empty,
        t.Project?.ClientUserId ?? string.Empty,
        t.Title,
        t.Description,
        t.Status.ToString(),
        t.Priority.ToString(),
        t.CreatedByUserId,
        NameFor(names, t.CreatedByUserId),
        t.CreatedAt,
        t.UpdatedAt,
        t.Comments.Count);
}
