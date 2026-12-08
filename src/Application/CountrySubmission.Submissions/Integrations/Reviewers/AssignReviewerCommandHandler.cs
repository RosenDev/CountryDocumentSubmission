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

namespace CountrySubmission.Submissions.Integrations.Reviewers;

internal sealed class AssignReviewerCommandHandler(
    SubmissionAccess access,
    ISubmissionRepository submissions,
    ICountryRepository countries,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    ILogger<AssignReviewerCommandHandler> logger)
    : IRequestHandler<AssignReviewerCommand, SubmissionDto>
{
    public async Task<SubmissionDto> Handle(AssignReviewerCommand command, CancellationToken cancellationToken)
    {
        var submission = await submissions.GetAsync(command.SubmissionId, cancellationToken)
            ?? throw new ResourceNotFoundException(nameof(Submission));
        await access.EnsureCanChangeAsync(submission, SubmissionOperation.AssignReviewer);

        var reviewerRole = await countries.FindRoleAsync(
            command.ReviewerId,
            submission.CountryId,
            CountryRole.Reviewer,
            cancellationToken);

        submission.AssignReviewer(
            currentUser.Id,
            command.ReviewerId,
            reviewerRole,
            timeProvider.GetUtcNowInMicroseconds());
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Reviewer {ReviewerId} assigned to submission {SubmissionId}",
            command.ReviewerId,
            submission.Id);
        return submission.ToDto();
    }
}
