using CountrySubmission.Application.Abstractions;
using CountrySubmission.Application.Common;
using CountrySubmission.Application.Features.Submissions;
using CountrySubmission.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace CountrySubmission.Application.Features.Reviewers;

public sealed record AssignReviewerCommand(Guid SubmissionId, Guid ReviewerId);

public sealed class AssignReviewerHandler(
    SubmissionAccess access,
    ISubmissionRepository submissions,
    ICountryDirectory directory,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    ILogger<AssignReviewerHandler> logger)
{
    public async Task<SubmissionSummary> HandleAsync(AssignReviewerCommand command, CancellationToken cancellationToken)
    {
        var submission = await access.AuthorizeCommandAsync(
            await submissions.GetAsync(command.SubmissionId, cancellationToken),
            SubmissionOperation.AssignReviewer);

        var reviewerRole = await directory.FindRoleAsync(
            command.ReviewerId,
            submission.CountryId,
            CountryRole.Reviewer,
            cancellationToken);

        submission.AssignReviewer(currentUser.Id, command.ReviewerId, reviewerRole, timeProvider.GetUtcNowInMicroseconds());
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Reviewer {ReviewerId} assigned to submission {SubmissionId}",
            command.ReviewerId,
            submission.Id);
        return SubmissionSummary.From(submission);
    }
}
