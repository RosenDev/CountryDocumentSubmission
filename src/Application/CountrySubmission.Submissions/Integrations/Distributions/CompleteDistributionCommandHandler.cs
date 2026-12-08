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

namespace CountrySubmission.Submissions.Integrations.Distributions;

internal sealed class CompleteDistributionCommandHandler(
    SubmissionAccess access,
    ISubmissionRepository submissions,
    ICountryRepository countries,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    ILogger<CompleteDistributionCommandHandler> logger)
    : IRequestHandler<CompleteDistributionCommand, SubmissionDto>
{
    public async Task<SubmissionDto> Handle(
        CompleteDistributionCommand command,
        CancellationToken cancellationToken)
    {
        var submission = await submissions.GetAsync(command.SubmissionId, cancellationToken)
            ?? throw new ResourceNotFoundException(nameof(Submission));
        await access.EnsureCanChangeAsync(submission, SubmissionOperation.CompleteDistribution);

        var recipient = await countries.FindRecipientAsync(command.RecipientId, cancellationToken);

        submission.CompleteDistribution(currentUser.Id, recipient, timeProvider.GetUtcNowInMicroseconds());
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Submission {SubmissionId} distributed to recipient {RecipientId}",
            submission.Id,
            command.RecipientId);
        return submission.ToDto();
    }
}
