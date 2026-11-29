using ClientPortal.Application.Common;

namespace ClientPortal.Application.Tickets;

/// <summary>
/// Application service for support tickets. Access is scoped the same way as
/// projects: consultants see everything, clients see tickets on their own
/// engagements only.
/// </summary>
public interface ITicketService
{
    Task<PagedResult<TicketDto>> GetTicketsAsync(string userId, bool isConsultant, ListQuery query, Guid? projectId = null);

    Task<TicketDetailDto?> GetTicketAsync(Guid id, string userId, bool isConsultant);

    /// <summary>Creates a ticket, or null if the target project is not accessible.</summary>
    Task<TicketDto?> CreateAsync(CreateTicketRequest request, string userId, bool isConsultant);

    /// <summary>Updates status (consultant action), or null if not found.</summary>
    Task<TicketDto?> UpdateStatusAsync(Guid id, string status, string userId, bool isConsultant);

    /// <summary>Adds a comment, or null if the ticket is not accessible.</summary>
    Task<CommentDto?> AddCommentAsync(Guid id, string body, string userId, bool isConsultant);
}
