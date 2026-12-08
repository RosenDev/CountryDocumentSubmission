using CountrySubmission.Common.Infrastructure;
using CountrySubmission.Common.Infrastructure.Filters;
using CountrySubmission.Submissions.Contracts.Commands;
using CountrySubmission.Submissions.Contracts.Models;
using CountrySubmission.Submissions.Contracts.Queries;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CountrySubmission.Api.Controllers;

[ApiController]
[Route("submissions/{id:guid}")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
public sealed class DocumentsController(IMediator mediator) : ControllerBase
{
    /// <summary>Upload or replace the working document: PDF or DOCX, up to 10 MB.</summary>
    [HttpPut("document")]
    [Consumes("multipart/form-data")]
    [UploadSizeLimit(UploadDocumentCommand.MaxFileSizeInBytes)]
    [ProducesResponseType<SubmissionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status413PayloadTooLarge)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status415UnsupportedMediaType)]
    public async Task<ActionResult<SubmissionDto>> Upload(
        Guid id,
        IFormFile file,
        CancellationToken cancellationToken)
    {
        var content = await file.ReadAllBytesAsync(cancellationToken);

        return await mediator.Send(
            new UploadDocumentCommand(id, file.FileName, file.ContentType, content),
            cancellationToken);
    }

    /// <summary>Download the working document. Owning Editor only; Reviewers read snapshots.</summary>
    [HttpGet("document")]
    [ProducesResponseType<Stream>(StatusCodes.Status200OK, "application/octet-stream")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<FileContentResult> DownloadDraft(
        Guid id,
        CancellationToken cancellationToken) =>
        Download(await mediator.Send(new GetDraftDocumentQuery(id), cancellationToken));

    /// <summary>List every submitted version, oldest first, without content.</summary>
    [HttpGet("snapshots")]
    [ProducesResponseType<IReadOnlyList<DocumentSnapshotDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<DocumentSnapshotDto>>> ListSnapshots(
        Guid id,
        CancellationToken cancellationToken) =>
        Ok(await mediator.Send(new GetDocumentSnapshotsQuery(id), cancellationToken));

    /// <summary>Download the exact document of one submitted version.</summary>
    [HttpGet("snapshots/{snapshotId:guid}/content")]
    [ProducesResponseType<Stream>(StatusCodes.Status200OK, "application/octet-stream")]
    public async Task<FileContentResult> DownloadSnapshot(
        Guid id,
        Guid snapshotId,
        CancellationToken cancellationToken) =>
        Download(await mediator.Send(new GetSnapshotContentQuery(id, snapshotId), cancellationToken));

    /// <summary>Always an attachment with a fixed type, so a browser never renders or re-interprets the file.</summary>
    private FileContentResult Download(DocumentContent document)
    {
        Response.Headers.XContentTypeOptions = "nosniff";
        Response.Headers.CacheControl = "private, no-store";
        return File(document.Content, document.ContentType, document.FileName);
    }
}
