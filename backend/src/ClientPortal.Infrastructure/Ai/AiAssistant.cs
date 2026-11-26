using System.Text;
using ClientPortal.Application.Ai;
using ClientPortal.Application.Common.Interfaces;
using ClientPortal.Domain.Entities;
using ClientPortal.Infrastructure.Persistence;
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

        if (project is null || (!isConsultant && project.ClientUserId != userId))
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

    private Task<SupportTicket?> LoadTicketAsync(Guid ticketId, string userId, bool isConsultant, CancellationToken ct) =>
        _db.SupportTickets
            .Include(t => t.Project)
            .Include(t => t.Comments)
            .Where(t => t.Id == ticketId && (isConsultant || t.Project!.ClientUserId == userId))
            .FirstOrDefaultAsync(ct);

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
