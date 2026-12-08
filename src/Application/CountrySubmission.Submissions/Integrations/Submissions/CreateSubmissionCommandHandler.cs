using CountrySubmission.Common.Infrastructure;
using CountrySubmission.Common.Infrastructure.Authentication;
using CountrySubmission.Submissions.Contracts.Commands;
using CountrySubmission.Submissions.Contracts.Models;
using CountrySubmission.Submissions.Domain;
using CountrySubmission.Submissions.Infrastructure.Data;
using CountrySubmission.Submissions.Infrastructure.Repositories;
using CountrySubmission.Submissions.Services.Authorization;
using MediatR;
using Microsoft.Extensions.Logging;

namespace CountrySubmission.Submissions.Integrations.Submissions;

internal sealed class CreateSubmissionCommandHandler(
    SubmissionAccess access,
    ISubmissionRepository submissions,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    ILogger<CreateSubmissionCommandHandler> logger)
    : IRequestHandler<CreateSubmissionCommand, SubmissionDto>
{
    public async Task<SubmissionDto> Handle(CreateSubmissionCommand command, CancellationToken cancellationToken)
    {
        await access.EnsureIsEditorAsync(command.CountryId, cancellationToken);

        var submission = Submission.Create(command.CountryId, currentUser.Id, timeProvider.GetUtcNowInMicroseconds());
        submissions.Add(submission);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Submission {SubmissionId} created for country {CountryId}",
            submission.Id,
            submission.CountryId);
        return submission.ToDto();
    }
}
