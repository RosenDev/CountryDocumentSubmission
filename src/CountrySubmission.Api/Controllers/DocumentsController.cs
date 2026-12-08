using CountrySubmission.Api.Middleware;
using CountrySubmission.Application.Features.Documents.Commands;
using CountrySubmission.Application.Features.Documents.Queries;
using CountrySubmission.Application.Features.Submissions;
using Microsoft.AspNetCore.Mvc;

namespace CountrySubmission.Api.Controllers;

[ApiController]
[Route("submissions/{id:guid}")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
public sealed class DocumentsController : ControllerBase
{
    /// <summary>Upload or replace the working document: PDF or DOCX, up to 10 MB.</summary>
    [HttpPut("document")]
    [ProducesResponseType<SubmissionSummary>(StatusCodes.Status200OK)]
    [Consumes("multipart/form-data")]
    [DocumentUploadLimit]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status413PayloadTooLarge)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status415UnsupportedMediaType)]
    public async Task<ActionResult<SubmissionSummary>> Upload(
        Guid id,
        IFormFile file,
        [FromServices] UploadDocumentHandler handler,
        CancellationToken cancellationToken)
    {
        var content = new byte[file.Length];
        await using (var stream = file.OpenReadStream())
        {
            await stream.ReadExactlyAsync(content, cancellationToken);
        }

        return await handler.HandleAsync(
            new UploadDocumentCommand(id, file.FileName, file.ContentType, content),
            cancellationToken);
    }

    /// <summary>Download the working document. Owning Editor only; Reviewers read snapshots.</summary>
    [HttpGet("document")]
    [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK, "application/octet-stream")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<FileContentResult> DownloadDraft(
        Guid id,
        [FromServices] GetDraftDocumentHandler handler,
        CancellationToken cancellationToken) =>
        Download(await handler.HandleAsync(new GetDraftDocumentQuery(id), cancellationToken));

    /// <summary>List every submitted version, oldest first, without content.</summary>
    [HttpGet("snapshots")]
    [ProducesResponseType<IReadOnlyList<DocumentSnapshotDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<DocumentSnapshotDto>>> ListSnapshots(
        Guid id,
        [FromServices] GetDocumentSnapshotsHandler handler,
        CancellationToken cancellationToken) =>
        Ok(await handler.HandleAsync(new GetDocumentSnapshotsQuery(id), cancellationToken));

    /// <summary>Download the exact document of one submitted version.</summary>
    [HttpGet("snapshots/{snapshotId:guid}/content")]
    [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK, "application/octet-stream")]
    public async Task<FileContentResult> DownloadSnapshot(
        Guid id,
        Guid snapshotId,
        [FromServices] GetSnapshotContentHandler handler,
        CancellationToken cancellationToken) =>
        Download(await handler.HandleAsync(new GetSnapshotContentQuery(id, snapshotId), cancellationToken));

    /// <summary>Always an attachment with a fixed type, so a browser never renders or re-interprets the file.</summary>
    private FileContentResult Download(DocumentContent document)
    {
        Response.Headers.XContentTypeOptions = "nosniff";
        Response.Headers.CacheControl = "private, no-store";
        return File(document.Content, document.ContentType, document.FileName);
    }
}
