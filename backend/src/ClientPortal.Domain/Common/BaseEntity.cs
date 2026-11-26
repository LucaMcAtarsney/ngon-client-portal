namespace ClientPortal.Domain.Common;

/// <summary>
/// Base type for all persisted aggregates. Provides a surrogate key and an
/// audit timestamp so every entity carries consistent creation metadata.
/// </summary>
public abstract class BaseEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
