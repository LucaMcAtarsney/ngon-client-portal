namespace ClientPortal.Application.Dashboard;

public record ProjectStatusCount(string Status, int Count);

public record RecentTicketDto(
    Guid Id,
    string Title,
    string Status,
    string Priority,
    string ProjectName,
    DateTimeOffset UpdatedAt);

/// <summary>
/// Aggregated snapshot for the landing dashboard. Scoped to the acting user:
/// clients see figures for their own engagements, consultants see the whole book.
/// </summary>
public record DashboardSummaryDto(
    int TotalProjects,
    int ActiveProjects,
    int OpenTickets,
    int TotalDocuments,
    IReadOnlyList<ProjectStatusCount> ProjectsByStatus,
    IReadOnlyList<RecentTicketDto> RecentTickets);
