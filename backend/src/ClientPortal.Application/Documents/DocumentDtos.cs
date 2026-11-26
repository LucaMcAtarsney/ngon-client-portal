namespace ClientPortal.Application.Documents;

public record DocumentDto(
    Guid Id,
    Guid ProjectId,
    string FileName,
    string ContentType,
    long SizeBytes,
    string UploadedByUserId,
    string UploadedByName,
    DateTimeOffset CreatedAt);

/// <summary>A document's binary content plus the metadata needed to serve it.</summary>
public record DocumentDownload(Stream Content, string FileName, string ContentType);
