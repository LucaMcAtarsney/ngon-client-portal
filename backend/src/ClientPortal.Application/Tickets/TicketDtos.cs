using System.ComponentModel.DataAnnotations;

namespace ClientPortal.Application.Tickets;

public record TicketDto(
    Guid Id,
    Guid ProjectId,
    string ProjectName,
    string ClientUserId,
    string Title,
    string Description,
    string Status,
    string Priority,
    string CreatedByUserId,
    string CreatedByName,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    int CommentCount);

public record CommentDto(
    Guid Id,
    string AuthorUserId,
    string AuthorName,
    string Body,
    DateTimeOffset CreatedAt);

public record TicketDetailDto(TicketDto Ticket, IReadOnlyList<CommentDto> Comments);

public record CreateTicketRequest
{
    [Required]
    public Guid ProjectId { get; init; }

    [Required, MaxLength(200)]
    public string Title { get; init; } = string.Empty;

    [MaxLength(4000)]
    public string Description { get; init; } = string.Empty;

    /// <summary>Low | Medium | High | Critical. Defaults to Medium.</summary>
    public string Priority { get; init; } = "Medium";
}

public record UpdateTicketStatusRequest
{
    [Required]
    public string Status { get; init; } = string.Empty;
}

public record AddCommentRequest
{
    [Required, MaxLength(4000)]
    public string Body { get; init; } = string.Empty;
}
