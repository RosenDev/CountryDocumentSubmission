using CountrySubmission.Application.Abstractions;
using CountrySubmission.Application.Common;
using CountrySubmission.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace CountrySubmission.Application.Features.Submissions.Commands;

/// <summary>Covers both the first submission and every resubmission.</summary>
public sealed record SubmitForReviewCommand(Guid SubmissionId);

public sealed class SubmitForReviewHandler(
    SubmissionAccess access,
    ISubmissionRepository submissions,
    ICountryDirectory directory,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    ILogger<SubmitForReviewHandler> logger)
{
    public async Task<SubmissionSummary> HandleAsync(SubmitForReviewCommand command, CancellationToken cancellationToken)
    {
        var submission = await access.AuthorizeCommandAsync(
            await submissions.GetWithDraftAsync(command.SubmissionId, cancellationToken),
            SubmissionOperation.Submit);

        // The role may have been revoked since the Reviewer was assigned, so it is looked up again.
        var reviewerRole = submission.AssignedReviewerId is { } reviewerId
            ? await directory.FindRoleAsync(reviewerId, submission.CountryId, CountryRole.Reviewer, cancellationToken)
            : null;

        submission.SubmitForReview(currentUser.Id, reviewerRole, timeProvider.GetUtcNowInMicroseconds());

        // Snapshot, attempt, status, concurrency token and audit entry are committed in one transaction.
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Submission {SubmissionId} submitted for review as attempt {AttemptNumber}",
            submission.Id,
            submission.AttemptCount);
        return SubmissionSummary.From(submission);
    }
}
