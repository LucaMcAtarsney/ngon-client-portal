using ClientPortal.Application.Common.Interfaces;
using ClientPortal.Application.Documents;
using ClientPortal.Domain.Entities;
using ClientPortal.Infrastructure.Persistence;
using ClientPortal.Infrastructure.Users;
using Microsoft.EntityFrameworkCore;

namespace ClientPortal.Infrastructure.Documents;

public class DocumentService : IDocumentService
{
    private readonly AppDbContext _db;
    private readonly IFileStorage _storage;

    public DocumentService(AppDbContext db, IFileStorage storage)
    {
        _db = db;
        _storage = storage;
    }

    public async Task<IReadOnlyList<DocumentDto>?> GetForProjectAsync(Guid projectId, string userId, bool isConsultant)
    {
        if (!await ProjectAccessibleAsync(projectId, userId, isConsultant))
            return null;

        var documents = (await _db.Documents
                .Where(d => d.ProjectId == projectId)
                .ToListAsync())
            .OrderByDescending(d => d.CreatedAt)
            .ToList();

        var names = await ResolveNamesAsync(documents.Select(d => d.UploadedByUserId));
        return documents.Select(d => Map(d, NameFor(names, d.UploadedByUserId))).ToList();
    }

    public async Task<DocumentDto?> UploadAsync(
        Guid projectId,
        Stream content,
        string fileName,
        string contentType,
        string userId,
        bool isConsultant,
        CancellationToken ct = default)
    {
        if (!await ProjectAccessibleAsync(projectId, userId, isConsultant))
            return null;

        var storageKey = await _storage.SaveAsync(content, fileName, ct);

        var document = new Document
        {
            ProjectId = projectId,
            FileName = Path.GetFileName(fileName),
            ContentType = string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType,
            SizeBytes = content.CanSeek ? content.Length : 0,
            StorageKey = storageKey,
            UploadedByUserId = userId
        };

        _db.Documents.Add(document);
        await _db.SaveChangesAsync(ct);

        var names = await ResolveNamesAsync(new[] { userId });
        return Map(document, NameFor(names, userId));
    }

    public async Task<DocumentDownload?> DownloadAsync(Guid documentId, string userId, bool isConsultant, CancellationToken ct = default)
    {
        var document = await _db.Documents
            .Include(d => d.Project)
            .FirstOrDefaultAsync(d => d.Id == documentId, ct);

        if (document is null || !await ClientScope.CanAccessAsync(_db, document.Project!.ClientUserId, userId, isConsultant))
            return null;

        var stream = await _storage.OpenReadAsync(document.StorageKey, ct);
        return stream is null ? null : new DocumentDownload(stream, document.FileName, document.ContentType);
    }

    private async Task<bool> ProjectAccessibleAsync(Guid projectId, string userId, bool isConsultant)
    {
        var project = await _db.Projects.AsNoTracking().FirstOrDefaultAsync(p => p.Id == projectId);
        return project is not null && await ClientScope.CanAccessAsync(_db, project.ClientUserId, userId, isConsultant);
    }

    private async Task<Dictionary<string, string>> ResolveNamesAsync(IEnumerable<string> userIds)
    {
        var ids = userIds.Distinct().ToList();
        return await _db.Users
            .Where(u => ids.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.DisplayName);
    }

    private static string NameFor(IReadOnlyDictionary<string, string> names, string userId) =>
        names.TryGetValue(userId, out var name) ? name : "Unknown user";

    private static DocumentDto Map(Document d, string uploadedByName) => new(
        d.Id, d.ProjectId, d.FileName, d.ContentType, d.SizeBytes,
        d.UploadedByUserId, uploadedByName, d.CreatedAt);
}
