using CountrySubmission.Application.Abstractions;
using CountrySubmission.Application.Common;
using Microsoft.Extensions.Logging;

namespace CountrySubmission.Application.Features.Submissions.Commands;

public sealed record ReturnSubmissionCommand(Guid SubmissionId, Guid DecisionAttemptId, string Reason);

public sealed class ReturnSubmissionHandler(
    SubmissionAccess access,
    ISubmissionRepository submissions,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    ILogger<ReturnSubmissionHandler> logger)
{
    public async Task<SubmissionSummary> HandleAsync(ReturnSubmissionCommand command, CancellationToken cancellationToken)
    {
        var submission = await access.AuthorizeCommandAsync(
            await submissions.GetWithPendingAttemptAsync(command.SubmissionId, cancellationToken),
            SubmissionOperation.Return);

        submission.ReturnForRevision(
            currentUser.Id,
            command.DecisionAttemptId,
            command.Reason,
            timeProvider.GetUtcNowInMicroseconds());
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Submission {SubmissionId} returned for revision", submission.Id);
        return SubmissionSummary.From(submission);
    }
}
