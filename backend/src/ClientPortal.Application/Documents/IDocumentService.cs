namespace ClientPortal.Application.Documents;

/// <summary>Application service for engagement documents, scoped by project access.</summary>
public interface IDocumentService
{
    /// <summary>Documents for a project, or null if the project is not accessible.</summary>
    Task<IReadOnlyList<DocumentDto>?> GetForProjectAsync(Guid projectId, string userId, bool isConsultant);

    /// <summary>Uploads a document, or null if the project is not accessible.</summary>
    Task<DocumentDto?> UploadAsync(
        Guid projectId,
        Stream content,
        string fileName,
        string contentType,
        string userId,
        bool isConsultant,
        CancellationToken ct = default);

    /// <summary>Opens a document for download, or null if missing/inaccessible.</summary>
    Task<DocumentDownload?> DownloadAsync(Guid documentId, string userId, bool isConsultant, CancellationToken ct = default);
}
