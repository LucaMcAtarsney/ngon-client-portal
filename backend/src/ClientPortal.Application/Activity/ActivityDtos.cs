namespace ClientPortal.Application.Activity;

public record ActivityDto(
    Guid Id,
    string ActorName,
    string Action,
    string EntityType,
    string Summary,
    string? LinkPath,
    DateTimeOffset CreatedAt);

/// <summary>Details needed to record one audit event. Actor is resolved by the service.</summary>
public record RecordActivity
{
    public string Action { get; init; } = string.Empty;
    public string EntityType { get; init; } = string.Empty;
    public string Summary { get; init; } = string.Empty;
    public string? ClientUserId { get; init; }
    public string? LinkPath { get; init; }
}
