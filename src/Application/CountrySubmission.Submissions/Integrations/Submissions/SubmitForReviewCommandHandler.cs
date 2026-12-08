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

internal sealed class SubmitForReviewCommandHandler(
    SubmissionAccess access,
    ISubmissionRepository submissions,
    ICountryRepository countries,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    ILogger<SubmitForReviewCommandHandler> logger)
    : IRequestHandler<SubmitForReviewCommand, SubmissionDto>
{
    public async Task<SubmissionDto> Handle(SubmitForReviewCommand command, CancellationToken cancellationToken)
    {
        var submission = await submissions.GetWithDraftAsync(command.SubmissionId, cancellationToken)
            ?? throw new ResourceNotFoundException(nameof(Submission));
        await access.EnsureCanChangeAsync(submission, SubmissionOperation.Submit);

        // The role may have been revoked since the Reviewer was assigned, so it is looked up again.
        var reviewerRole = submission.AssignedReviewerId is { } reviewerId
            ? await countries.FindRoleAsync(reviewerId, submission.CountryId, CountryRole.Reviewer, cancellationToken)
            : null;

        submission.SubmitForReview(currentUser.Id, reviewerRole, timeProvider.GetUtcNowInMicroseconds());

        // Snapshot, attempt, status, concurrency token and audit entry are committed in one transaction.
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Submission {SubmissionId} submitted for review as attempt {AttemptNumber}",
            submission.Id,
            submission.AttemptCount);
        return submission.ToDto();
    }
}
