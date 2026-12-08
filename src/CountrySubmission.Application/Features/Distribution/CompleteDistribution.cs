using CountrySubmission.Application.Abstractions;
using CountrySubmission.Application.Common;
using CountrySubmission.Application.Features.Submissions;
using Microsoft.Extensions.Logging;

namespace CountrySubmission.Application.Features.Distribution;

public sealed record CompleteDistributionCommand(Guid SubmissionId, Guid RecipientId);

public sealed class CompleteDistributionHandler(
    SubmissionAccess access,
    ISubmissionRepository submissions,
    ICountryDirectory directory,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    ILogger<CompleteDistributionHandler> logger)
{
    public async Task<SubmissionSummary> HandleAsync(
        CompleteDistributionCommand command,
        CancellationToken cancellationToken)
    {
        var submission = await access.AuthorizeCommandAsync(
            await submissions.GetAsync(command.SubmissionId, cancellationToken),
            SubmissionOperation.CompleteDistribution);

        var recipient = await directory.FindRecipientAsync(command.RecipientId, cancellationToken);

        submission.CompleteDistribution(currentUser.Id, recipient, timeProvider.GetUtcNowInMicroseconds());
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Submission {SubmissionId} distributed to recipient {RecipientId}",
            submission.Id,
            command.RecipientId);
        return SubmissionSummary.From(submission);
    }
}
