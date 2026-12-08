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

namespace CountrySubmission.Submissions.Handlers.Submissions;

internal sealed class WithdrawSubmissionCommandHandler(
    SubmissionAccess access,
    ISubmissionRepository submissions,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    ILogger<WithdrawSubmissionCommandHandler> logger)
    : IRequestHandler<WithdrawSubmissionCommand, SubmissionDto>
{
    public async Task<SubmissionDto> Handle(WithdrawSubmissionCommand command, CancellationToken cancellationToken)
    {
        var submission = await submissions.GetWithPendingAttemptAsync(command.SubmissionId, cancellationToken)
            ?? throw new ResourceNotFoundException(nameof(Submission));
        await access.EnsureCanChangeAsync(submission, SubmissionOperation.Withdraw);

        submission.WithdrawFromReview(currentUser.Id, timeProvider.GetUtcNowInMicroseconds());
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Submission {SubmissionId} withdrawn from review", submission.Id);
        return submission.ToDto();
    }
}
