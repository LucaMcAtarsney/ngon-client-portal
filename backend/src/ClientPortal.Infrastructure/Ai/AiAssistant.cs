using System.Text;
using ClientPortal.Application.Ai;
using ClientPortal.Application.Common.Interfaces;
using ClientPortal.Domain.Entities;
using ClientPortal.Domain.Enums;
using ClientPortal.Infrastructure.Persistence;
using ClientPortal.Infrastructure.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ClientPortal.Infrastructure.Ai;

public class AiAssistant : IAiAssistant
{
    private readonly IChatModel _chat;
    private readonly AppDbContext _db;
    private readonly AiOptions _options;

    public AiAssistant(IChatModel chat, AppDbContext db, IOptions<AiOptions> options)
    {
        _chat = chat;
        _db = db;
        _options = options.Value;
    }

    public async Task<AiStatus> GetStatusAsync(CancellationToken ct = default) =>
        new(await _chat.IsAvailableAsync(ct), _options.Model);

    public async Task<IAsyncEnumerable<string>?> StreamTicketSummaryAsync(
        Guid ticketId, string userId, bool isConsultant, CancellationToken ct = default)
    {
        var ticket = await LoadTicketAsync(ticketId, userId, isConsultant, ct);
        if (ticket is null)
            return null;

        const string system =
            "You are a support assistant for a software consultancy. Summarise the ticket below for a " +
            "busy consultant in 2-3 short sentences: the core problem, what's been said, and the current " +
            "state. Be factual and concise. Do not invent details.";

        return _chat.StreamAsync(system, DescribeTicket(ticket), ct);
    }

    public async Task<IAsyncEnumerable<string>?> StreamDraftReplyAsync(
        Guid ticketId, string userId, bool isConsultant, CancellationToken ct = default)
    {
        var ticket = await LoadTicketAsync(ticketId, userId, isConsultant, ct);
        if (ticket is null)
            return null;

        const string system =
            "You are a consultant replying to a client's support ticket. Draft a professional, empathetic " +
            "reply that acknowledges the issue and suggests a clear next step. Keep it to a short paragraph. " +
            "Write only the reply text, with no preamble or signature.";

        return _chat.StreamAsync(system, DescribeTicket(ticket), ct);
    }

    public async Task<IAsyncEnumerable<string>?> StreamProjectDigestAsync(
        Guid projectId, string userId, bool isConsultant, CancellationToken ct = default)
    {
        var project = await _db.Projects
            .Include(p => p.Tickets)
            .Include(p => p.Documents)
            .FirstOrDefaultAsync(p => p.Id == projectId, ct);

        if (project is null || !await ClientScope.CanAccessAsync(_db, project.ClientUserId, userId, isConsultant, ct))
            return null;

        const string system =
            "You are a consultant writing a brief, client-facing status update for an engagement. Use the " +
            "data below to write 3-4 sentences covering overall status, open issues and momentum. Keep it " +
            "reassuring but honest. Do not invent details beyond the data.";

        return _chat.StreamAsync(system, DescribeProject(project), ct);
    }

    public async Task<PrioritySuggestion> SuggestPriorityAsync(
        string title, string description, CancellationToken ct = default)
    {
        const string system =
            "You triage software support tickets. Given the title and description, choose a priority. " +
            "Answer on two lines: line 1 is exactly one of Low, Medium, High, Critical; line 2 is a brief " +
            "reason (max 15 words).";

        var prompt = $"Title: {title}\nDescription: {description}";
        var text = (await _chat.CompleteAsync(system, prompt, ct)).Trim();

        var priority = new[] { "Critical", "High", "Medium", "Low" }
            .FirstOrDefault(p => text.Contains(p, StringComparison.OrdinalIgnoreCase)) ?? "Medium";

        // Reason = the most descriptive line that isn't just the priority word.
        var reason = text
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(l => l.TrimStart('-', '*', ' '))
            .FirstOrDefault(l => l.Length > priority.Length + 2 && !l.Equals(priority, StringComparison.OrdinalIgnoreCase))
            ?? "Based on the reported impact.";

        // Drop a redundant leading "<priority> -/:" label the model may echo.
        if (reason.StartsWith(priority, StringComparison.OrdinalIgnoreCase))
            reason = reason[priority.Length..].TrimStart(' ', '-', ':', '–', '—', '.');

        if (string.IsNullOrWhiteSpace(reason))
            reason = "Based on the reported impact.";

        if (reason.Length > 160)
            reason = reason[..160].TrimEnd() + "…";

        return new PrioritySuggestion(priority, char.ToUpperInvariant(reason[0]) + reason[1..]);
    }

    public async Task<IAsyncEnumerable<string>> StreamAssistantReplyAsync(
        IReadOnlyList<ChatMessage> conversation, string userId, bool isConsultant, CancellationToken ct = default)
    {
        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, ct);
        var name = user?.DisplayName ?? "there";
        var role = isConsultant ? "consultant" : "client";
        var snapshot = await BuildSnapshotAsync(userId, isConsultant, ct);

        var navSections = isConsultant
            ? "Dashboard, Projects, Tickets, Invoices and Clients"
            : "Dashboard, Projects, Tickets and Invoices";

        var createNote = isConsultant
            ? "- Consultants create records with the '+ New…' button at the top of each section " +
              "(e.g. '+ New project', '+ New invoice', '+ New client'). Clients raise tickets with '+ Raise ticket'.\n"
            : "- You raise a support request with the '+ Raise ticket' button on the Tickets page. Creating " +
              "projects, invoices and client accounts is done by your consultant.\n";

        var clientsLine = isConsultant
            ? "- Clients: manage client accounts; open a client to see their engagements.\n"
            : "";

        var system =
            $"You are 'ngon', the assistant built into the Ngon Client Portal. Help {name} (a {role}) use the " +
            "app and answer questions about their data. Keep answers short, factual and practical, in British English.\n\n" +
            "Accuracy rules — follow strictly:\n" +
            "- Only describe features, pages and buttons listed below. Never invent UI, fields or behaviour.\n" +
            "- Do NOT guess where things are on screen. Explain actions by naming the section and button to use, " +
            "not screen positions, unless a position is stated below.\n" +
            "- For questions about data, use only the snapshot below; if the answer is not there, say you do not have it.\n\n" +
            "The interface:\n" +
            $"- Navigation is a fixed sidebar down the LEFT-hand side, listing: {navSections}.\n" +
            "- To sign out: in that left sidebar, scroll to the very bottom (below your name) and click 'sign out'.\n" +
            "- The light/dark theme toggle sits next to 'sign out' at the bottom of the left sidebar.\n\n" +
            "What each section does:\n" +
            "- Dashboard: KPI counts, a 'projects by status' breakdown and recent tickets.\n" +
            "- Projects: client engagements, each with a status, documents and support tickets.\n" +
            "- Tickets: support requests with a threaded conversation and an Open → In Progress → Resolved → Closed " +
            "status. On a ticket, AI buttons can summarise the thread or draft a reply.\n" +
            "- Invoices: itemised bills with a Draft → Sent → Paid flow; an invoice is 'overdue' when it is Sent and " +
            "past its due date. Open an invoice to print or save it as PDF.\n" +
            clientsLine +
            createNote +
            "\n" +
            $"Data snapshot ({role}):\n{snapshot}";

        var messages = new List<ChatMessage> { new("system", system) };
        messages.AddRange(conversation.Where(m => m.Role is "user" or "assistant").TakeLast(8));

        return _chat.StreamChatAsync(messages, ct);
    }

    private async Task<string> BuildSnapshotAsync(string userId, bool isConsultant, CancellationToken ct)
    {
        var projectsQuery = _db.Projects.Include(p => p.Tickets).AsNoTracking().AsQueryable();
        var ticketsQuery = _db.SupportTickets.Include(t => t.Project).AsNoTracking().AsQueryable();
        var invoicesQuery = _db.Invoices.Include(i => i.Project).Include(i => i.Lines).AsNoTracking().AsQueryable();

        if (!isConsultant)
        {
            var visibleIds = await ClientScope.VisibleClientIdsAsync(_db, userId, ct);
            projectsQuery = projectsQuery.Where(p => visibleIds.Contains(p.ClientUserId));
            ticketsQuery = ticketsQuery.Where(t => visibleIds.Contains(t.Project!.ClientUserId));
            invoicesQuery = invoicesQuery.Where(i => visibleIds.Contains(i.ClientUserId));
        }

        var projects = await projectsQuery.ToListAsync(ct);
        var tickets = await ticketsQuery.ToListAsync(ct);
        var invoices = await invoicesQuery.ToListAsync(ct);

        var clientIds = projects.Select(p => p.ClientUserId)
            .Concat(invoices.Select(i => i.ClientUserId))
            .Distinct()
            .ToList();
        var clientUsers = await _db.Users.AsNoTracking()
            .Where(u => clientIds.Contains(u.Id))
            .Select(u => new { u.Id, u.DisplayName, u.CompanyName })
            .ToListAsync(ct);
        var names = clientUsers.ToDictionary(u => u.Id, u => u.DisplayName);
        string NameOf(string id) => names.TryGetValue(id, out var n) ? n : "unknown client";

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var sb = new StringBuilder();

        if (isConsultant)
        {
            var byClient = projects.GroupBy(p => p.ClientUserId).ToDictionary(g => g.Key, g => g.Count());
            sb.AppendLine("Clients:");
            foreach (var c in clientUsers.OrderBy(c => c.DisplayName))
            {
                var company = string.IsNullOrWhiteSpace(c.CompanyName) ? "" : $" ({c.CompanyName})";
                sb.AppendLine($"- {c.DisplayName}{company} — {byClient.GetValueOrDefault(c.Id)} project(s)");
            }
            sb.AppendLine();
        }

        sb.AppendLine("Projects:");
        foreach (var p in projects.Take(25))
        {
            var open = p.Tickets.Count(t => t.Status is TicketStatus.Open or TicketStatus.InProgress);
            var owner = isConsultant ? $" — client {NameOf(p.ClientUserId)}" : "";
            sb.AppendLine($"- {p.Name} — {p.Status} — {open} open ticket(s){owner}");
        }
        sb.AppendLine();

        sb.AppendLine("Tickets:");
        foreach (var t in tickets.Take(25))
            sb.AppendLine($"- {t.Title} — {t.Status}/{t.Priority} — {t.Project?.Name}");
        sb.AppendLine();

        sb.AppendLine("Invoices:");
        foreach (var i in invoices.Take(25))
        {
            var overdue = i.Status == InvoiceStatus.Sent && i.DueDate < today ? " (overdue)" : "";
            var owner = isConsultant ? $" — {NameOf(i.ClientUserId)}" : "";
            sb.AppendLine($"- {i.Number} — {i.Status}{overdue} — £{i.Total:0.##} — due {i.DueDate}{owner}");
        }

        return sb.ToString();
    }

    private async Task<SupportTicket?> LoadTicketAsync(Guid ticketId, string userId, bool isConsultant, CancellationToken ct)
    {
        var ticket = await _db.SupportTickets
            .Include(t => t.Project)
            .Include(t => t.Comments)
            .FirstOrDefaultAsync(t => t.Id == ticketId, ct);

        if (ticket is null || !await ClientScope.CanAccessAsync(_db, ticket.Project!.ClientUserId, userId, isConsultant, ct))
            return null;

        return ticket;
    }

    private static string DescribeTicket(SupportTicket ticket)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Project: {ticket.Project?.Name}");
        sb.AppendLine($"Title: {ticket.Title}");
        sb.AppendLine($"Status: {ticket.Status}; Priority: {ticket.Priority}");
        sb.AppendLine($"Description: {ticket.Description}");

        if (ticket.Comments.Count > 0)
        {
            sb.AppendLine("Conversation:");
            foreach (var c in ticket.Comments.OrderBy(c => c.CreatedAt))
                sb.AppendLine($"- {c.Body}");
        }

        return sb.ToString();
    }

    private static string DescribeProject(Project project)
    {
        var open = project.Tickets.Count(t => t.Status is Domain.Enums.TicketStatus.Open or Domain.Enums.TicketStatus.InProgress);
        var sb = new StringBuilder();
        sb.AppendLine($"Project: {project.Name}");
        sb.AppendLine($"Status: {project.Status}");
        sb.AppendLine($"Description: {project.Description}");
        sb.AppendLine($"Open tickets: {open} of {project.Tickets.Count}; Documents shared: {project.Documents.Count}");
        return sb.ToString();
    }
}
