using ClientPortal.Application.Documents;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClientPortal.Api.Controllers;

[Authorize]
public class DocumentsController : ApiControllerBase
{
    private const long MaxUploadBytes = 25 * 1024 * 1024; // 25 MB

    private readonly IDocumentService _documents;

    public DocumentsController(IDocumentService documents) => _documents = documents;

    /// <summary>Lists documents for an accessible project.</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<DocumentDto>>> GetForProject([FromQuery] Guid projectId)
    {
        var documents = await _documents.GetForProjectAsync(projectId, CurrentUserId, IsConsultant);
        return documents is null ? NotFound() : Ok(documents);
    }

    /// <summary>Uploads a document to an accessible project.</summary>
    [HttpPost]
    [RequestSizeLimit(MaxUploadBytes)]
    public async Task<ActionResult<DocumentDto>> Upload([FromForm] Guid projectId, IFormFile file)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new { message = "A non-empty file is required." });

        if (file.Length > MaxUploadBytes)
            return BadRequest(new { message = "File exceeds the 25 MB limit." });

        await using var stream = file.OpenReadStream();
        var created = await _documents.UploadAsync(
            projectId, stream, file.FileName, file.ContentType, CurrentUserId, IsConsultant, HttpContext.RequestAborted);

        return created is null
            ? NotFound(new { message = "Project not found or not accessible." })
            : Ok(created);
    }

    /// <summary>Streams a document's content as a download.</summary>
    [HttpGet("{id:guid}/download")]
    public async Task<IActionResult> Download(Guid id)
    {
        var download = await _documents.DownloadAsync(id, CurrentUserId, IsConsultant, HttpContext.RequestAborted);
        if (download is null)
            return NotFound();

        return File(download.Content, download.ContentType, download.FileName);
    }
}
