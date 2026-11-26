using ClientPortal.Application.Common.Interfaces;
using Microsoft.Extensions.Options;

namespace ClientPortal.Infrastructure.Storage;

/// <summary>
/// Stores blobs on the local filesystem. Keys are opaque GUID-based names so the
/// original (untrusted) file name never touches the disk path.
/// </summary>
public class LocalFileStorage : IFileStorage
{
    private readonly string _root;

    public LocalFileStorage(IOptions<LocalFileStorageOptions> options)
    {
        _root = Path.GetFullPath(options.Value.LocalPath);
        Directory.CreateDirectory(_root);
    }

    public async Task<string> SaveAsync(Stream content, string fileName, CancellationToken ct = default)
    {
        var key = $"{Guid.NewGuid():N}{Path.GetExtension(fileName)}";
        var path = Path.Combine(_root, key);

        await using var target = File.Create(path);
        await content.CopyToAsync(target, ct);

        return key;
    }

    public Task<Stream?> OpenReadAsync(string storageKey, CancellationToken ct = default)
    {
        var path = ResolveWithinRoot(storageKey);
        Stream? stream = File.Exists(path) ? File.OpenRead(path) : null;
        return Task.FromResult(stream);
    }

    public Task DeleteAsync(string storageKey, CancellationToken ct = default)
    {
        var path = ResolveWithinRoot(storageKey);
        if (File.Exists(path))
            File.Delete(path);
        return Task.CompletedTask;
    }

    /// <summary>Guards against path traversal by confirming the key stays under the root.</summary>
    private string ResolveWithinRoot(string storageKey)
    {
        var path = Path.GetFullPath(Path.Combine(_root, storageKey));
        if (!path.StartsWith(_root, StringComparison.Ordinal))
            throw new InvalidOperationException("Resolved storage path escapes the storage root.");
        return path;
    }
}
