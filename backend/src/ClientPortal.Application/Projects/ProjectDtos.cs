using System.ComponentModel.DataAnnotations;

namespace ClientPortal.Application.Projects;

public record ProjectDto(
    Guid Id,
    string Name,
    string Description,
    string Status,
    string ClientUserId,
    string ClientName,
    DateOnly StartDate,
    DateOnly? TargetEndDate,
    DateTimeOffset CreatedAt,
    int DocumentCount,
    int OpenTicketCount);

public record CreateProjectRequest
{
    [Required, MaxLength(200)]
    public string Name { get; init; } = string.Empty;

    [MaxLength(4000)]
    public string Description { get; init; } = string.Empty;

    [Required]
    public string ClientUserId { get; init; } = string.Empty;

    [Required]
    public DateOnly StartDate { get; init; }

    public DateOnly? TargetEndDate { get; init; }
}

public record UpdateProjectRequest
{
    [Required, MaxLength(200)]
    public string Name { get; init; } = string.Empty;

    [MaxLength(4000)]
    public string Description { get; init; } = string.Empty;

    [Required]
    public string Status { get; init; } = string.Empty;

    public DateOnly? TargetEndDate { get; init; }
}
