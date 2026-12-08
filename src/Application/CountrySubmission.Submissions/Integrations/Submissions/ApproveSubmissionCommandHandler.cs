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

namespace CountrySubmission.Submissions.Integrations.Submissions;

internal sealed class ApproveSubmissionCommandHandler(
    SubmissionAccess access,
    ISubmissionRepository submissions,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    ILogger<ApproveSubmissionCommandHandler> logger)
    : IRequestHandler<ApproveSubmissionCommand, SubmissionDto>
{
    public async Task<SubmissionDto> Handle(ApproveSubmissionCommand command, CancellationToken cancellationToken)
    {
        var submission = await submissions.GetWithPendingAttemptAsync(command.SubmissionId, cancellationToken)
            ?? throw new ResourceNotFoundException(nameof(Submission));
        await access.EnsureCanChangeAsync(submission, SubmissionOperation.Approve);

        submission.Approve(currentUser.Id, command.DecisionAttemptId, timeProvider.GetUtcNowInMicroseconds());
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Submission {SubmissionId} approved with snapshot {SnapshotId}",
            submission.Id,
            submission.ApprovedSnapshotId);
        return submission.ToDto();
    }
}
