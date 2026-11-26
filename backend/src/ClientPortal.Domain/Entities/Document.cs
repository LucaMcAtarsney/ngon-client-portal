using ClientPortal.Domain.Common;

namespace ClientPortal.Domain.Entities;

/// <summary>
/// Metadata for a file shared on an engagement. The binary itself is stored by
/// the infrastructure layer (local disk in development, Azure Blob Storage in
/// production); this entity only tracks the pointer and audit information.
/// </summary>
public class Document : BaseEntity
{
    public Guid ProjectId { get; set; }

    public Project? Project { get; set; }

    public string FileName { get; set; } = string.Empty;

    public string ContentType { get; set; } = "application/octet-stream";

    public long SizeBytes { get; set; }

    /// <summary>Relative key/path used by the storage provider to retrieve the blob.</summary>
    public string StorageKey { get; set; } = string.Empty;

    public string UploadedByUserId { get; set; } = string.Empty;
}
