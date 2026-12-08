using CountrySubmission.Common.Infrastructure;
using CountrySubmission.Common.Infrastructure.Filters;
using CountrySubmission.Submissions.Contracts.Commands;
using CountrySubmission.Submissions.Contracts.Models;
using CountrySubmission.Submissions.Contracts.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CountrySubmission.Api.Controllers;

[ApiController]
[Authorize]
[Route("submissions/{id:guid}")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
public sealed class DocumentsController(IMediator mediator) : ControllerBase
{
    [HttpPut("document")]
    [EndpointSummary("Upload or replace the working document: PDF or DOCX, up to 10 MB.")]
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

    [HttpGet("document")]
    [EndpointSummary("Download the working document. Owning Editor only; Reviewers read snapshots.")]
    [ProducesResponseType<Stream>(StatusCodes.Status200OK, "application/octet-stream")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<FileContentResult> DownloadDraft(
        Guid id,
        CancellationToken cancellationToken) =>
        Download(await mediator.Send(new GetDraftDocumentQuery(id), cancellationToken));

    [HttpGet("snapshots")]
    [EndpointSummary("List every submitted version, oldest first, without content.")]
    [ProducesResponseType<IReadOnlyList<DocumentSnapshotDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<DocumentSnapshotDto>>> ListSnapshots(
        Guid id,
        CancellationToken cancellationToken) =>
        Ok(await mediator.Send(new GetDocumentSnapshotsQuery(id), cancellationToken));

    [HttpGet("snapshots/{snapshotId:guid}/content")]
    [EndpointSummary("Download the exact document of one submitted version.")]
    [ProducesResponseType<Stream>(StatusCodes.Status200OK, "application/octet-stream")]
    public async Task<FileContentResult> DownloadSnapshot(
        Guid id,
        Guid snapshotId,
        CancellationToken cancellationToken) =>
        Download(await mediator.Send(new GetSnapshotContentQuery(id, snapshotId), cancellationToken));

    private FileContentResult Download(DocumentContent document)
    {
        Response.Headers.XContentTypeOptions = "nosniff";
        Response.Headers.CacheControl = "private, no-store";
        return File(document.Content, document.ContentType, document.FileName);
    }
}
