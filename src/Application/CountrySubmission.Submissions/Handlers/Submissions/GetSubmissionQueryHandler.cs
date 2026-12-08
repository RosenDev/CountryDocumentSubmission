using CountrySubmission.Common.Infrastructure.Authentication;
using CountrySubmission.Common.Infrastructure.Exceptions;
using CountrySubmission.Submissions.Contracts.Models;
using CountrySubmission.Submissions.Contracts.Queries;
using CountrySubmission.Submissions.Domain;
using CountrySubmission.Submissions.Infrastructure.Repositories;
using CountrySubmission.Submissions.Services;
using CountrySubmission.Submissions.Services.Authorization;
using MediatR;

namespace CountrySubmission.Submissions.Handlers.Submissions;

internal sealed class GetSubmissionQueryHandler(
    SubmissionAccess access,
    ISubmissionReadRepository submissions,
    ICurrentUser currentUser)
    : IRequestHandler<GetSubmissionQuery, SubmissionDetailsDto>
{
    public async Task<SubmissionDetailsDto> Handle(GetSubmissionQuery query, CancellationToken cancellationToken)
    {
        await access.EnsureCanReadAsync(query.SubmissionId, SubmissionOperation.Read, cancellationToken);

        var model = await submissions.FindDetailsAsync(query.SubmissionId, cancellationToken)
            ?? throw new ResourceNotFoundException(nameof(Submission));

        var role = SubmissionPermissions.GetRole(currentUser.Id, model.Submission.AssignedReviewerId);
        var canReadDraft = SubmissionPermissions.IsPermitted(role, SubmissionOperation.ReadDraftDocument);
        var actions = Enum.GetValues<WorkflowAction>()
            .Where(action => SubmissionPermissions.IsPermitted(role, action) && IsAvailable(model, action))
            .ToList();

        return model.ToDetailsDto(canReadDraft ? model.DraftDocument : null, actions);
    }

    private static bool IsAvailable(SubmissionReadModel model, WorkflowAction action) =>
        SubmissionStateMachine.IsAllowed(model.Submission.Status, action)
        && (action != WorkflowAction.SubmitForReview
            || (model.DraftDocument is not null && model.Submission.AssignedReviewerId is not null));
}
