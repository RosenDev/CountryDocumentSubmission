using CountrySubmission.Application.Abstractions;
using CountrySubmission.Application.Common;
using CountrySubmission.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace CountrySubmission.Application.Features.Submissions.Commands;

public sealed record CreateSubmissionCommand(Guid CountryId);

public sealed class CreateSubmissionHandler(
    SubmissionAccess access,
    ISubmissionRepository submissions,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    ILogger<CreateSubmissionHandler> logger)
{
    public async Task<SubmissionSummary> HandleAsync(CreateSubmissionCommand command, CancellationToken cancellationToken)
    {
        await access.AuthorizeCountryAsync(command.CountryId, CountryOperation.CreateSubmission);

        var submission = Submission.Create(command.CountryId, currentUser.Id, timeProvider.GetUtcNowInMicroseconds());
        submissions.Add(submission);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Submission {SubmissionId} created for country {CountryId}", submission.Id, submission.CountryId);
        return SubmissionSummary.From(submission);
    }
}
