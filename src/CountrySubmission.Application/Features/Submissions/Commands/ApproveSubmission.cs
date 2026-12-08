using CountrySubmission.Application.Abstractions;
using CountrySubmission.Application.Common;
using Microsoft.Extensions.Logging;

namespace CountrySubmission.Application.Features.Submissions.Commands;

public sealed record ApproveSubmissionCommand(Guid SubmissionId, Guid DecisionAttemptId);

public sealed class ApproveSubmissionHandler(
    SubmissionAccess access,
    ISubmissionRepository submissions,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    ILogger<ApproveSubmissionHandler> logger)
{
    public async Task<SubmissionSummary> HandleAsync(ApproveSubmissionCommand command, CancellationToken cancellationToken)
    {
        var submission = await access.AuthorizeCommandAsync(
            await submissions.GetWithPendingAttemptAsync(command.SubmissionId, cancellationToken),
            SubmissionOperation.Approve);

        submission.Approve(currentUser.Id, command.DecisionAttemptId, timeProvider.GetUtcNowInMicroseconds());
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Submission {SubmissionId} approved with snapshot {SnapshotId}",
            submission.Id,
            submission.ApprovedSnapshotId);
        return SubmissionSummary.From(submission);
    }
}
