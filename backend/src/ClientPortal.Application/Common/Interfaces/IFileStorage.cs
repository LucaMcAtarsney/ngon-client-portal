namespace ClientPortal.Application.Common.Interfaces;

/// <summary>
/// Abstraction over blob storage. Implemented by local disk in development and
/// intended to be swapped for Azure Blob Storage in production without touching
/// the application layer.
/// </summary>
public interface IFileStorage
{
    /// <summary>Persists content and returns an opaque storage key.</summary>
    Task<string> SaveAsync(Stream content, string fileName, CancellationToken ct = default);

    /// <summary>Opens a read stream for a stored blob, or null if it is missing.</summary>
    Task<Stream?> OpenReadAsync(string storageKey, CancellationToken ct = default);

    Task DeleteAsync(string storageKey, CancellationToken ct = default);
}
