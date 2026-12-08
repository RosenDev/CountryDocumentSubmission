using CountrySubmission.Application.Abstractions;
using CountrySubmission.Application.Common;
using CountrySubmission.Application.Features.Submissions;
using CountrySubmission.Domain.ValueObjects;
using Microsoft.Extensions.Logging;

namespace CountrySubmission.Application.Features.Documents.Commands;

public sealed record UploadDocumentCommand(Guid SubmissionId, string? FileName, string? ContentType, byte[] Content);

public sealed class UploadDocumentHandler(
    SubmissionAccess access,
    ISubmissionRepository submissions,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    ILogger<UploadDocumentHandler> logger)
{
    public async Task<SubmissionSummary> HandleAsync(UploadDocumentCommand command, CancellationToken cancellationToken)
    {
        var submission = await access.AuthorizeCommandAsync(
            await submissions.GetWithDraftAsync(command.SubmissionId, cancellationToken),
            SubmissionOperation.UpdateDocument);

        var file = DocumentFile.Create(command.FileName, command.ContentType, command.Content);
        submission.UploadDocument(currentUser.Id, file, timeProvider.GetUtcNowInMicroseconds());
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Draft document of {FileSize} bytes stored for submission {SubmissionId}",
            file.Size,
            submission.Id);
        return SubmissionSummary.From(submission);
    }
}
