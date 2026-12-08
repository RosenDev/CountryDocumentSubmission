using CountrySubmission.Common.Infrastructure;
using CountrySubmission.Common.Infrastructure.Authentication;
using CountrySubmission.Common.Infrastructure.Exceptions;
using CountrySubmission.Submissions.Contracts.Commands;
using CountrySubmission.Submissions.Contracts.Models;
using CountrySubmission.Submissions.Domain;
using CountrySubmission.Submissions.Infrastructure.Data;
using CountrySubmission.Submissions.Infrastructure.Repositories;
using CountrySubmission.Submissions.Services.Authorization;
using MediatR;
using Microsoft.Extensions.Logging;

namespace CountrySubmission.Submissions.Integrations.Documents;

internal sealed class UploadDocumentCommandHandler(
    SubmissionAccess access,
    ISubmissionRepository submissions,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    ILogger<UploadDocumentCommandHandler> logger)
    : IRequestHandler<UploadDocumentCommand, SubmissionDto>
{
    public async Task<SubmissionDto> Handle(UploadDocumentCommand command, CancellationToken cancellationToken)
    {
        var submission = await submissions.GetWithDraftAsync(command.SubmissionId, cancellationToken)
            ?? throw new ResourceNotFoundException(nameof(Submission));
        await access.EnsureCanChangeAsync(submission, SubmissionOperation.UpdateDocument);

        var file = DocumentFile.Create(command.FileName, command.ContentType, command.Content);
        submission.UploadDocument(currentUser.Id, file, timeProvider.GetUtcNowInMicroseconds());
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Draft document of {FileSize} bytes stored for submission {SubmissionId}",
            file.Size,
            submission.Id);
        return submission.ToDto();
    }
}
