using CountrySubmission.Common.Infrastructure.Authentication;
using CountrySubmission.Common.Infrastructure.Exceptions;
using CountrySubmission.Submissions.Contracts.Models;
using CountrySubmission.Submissions.Contracts.Queries;
using CountrySubmission.Submissions.Domain;
using CountrySubmission.Submissions.Infrastructure.Repositories;
using CountrySubmission.Submissions.Services;
using CountrySubmission.Submissions.Services.Authorization;
using MediatR;

namespace CountrySubmission.Submissions.Integrations.Submissions;

internal sealed class GetSubmissionQueryHandler(
    SubmissionAccess access,
    ISubmissionReadRepository submissions,
    ICurrentUser currentUser)
    : IRequestHandler<GetSubmissionQuery, SubmissionDetailsDto>
{
    private static readonly WorkflowAction[] EditorActions =
    [
        WorkflowAction.UploadDocument,
        WorkflowAction.AssignReviewer,
        WorkflowAction.SubmitForReview,
        WorkflowAction.CompleteDistribution
    ];

    private static readonly WorkflowAction[] ReviewerActions =
    [
        WorkflowAction.Approve,
        WorkflowAction.ReturnForRevision
    ];

    public async Task<SubmissionDetailsDto> Handle(GetSubmissionQuery query, CancellationToken cancellationToken)
    {
        await access.EnsureCanReadAsync(query.SubmissionId, SubmissionOperation.Read, cancellationToken);

        var model = await submissions.FindDetailsAsync(query.SubmissionId, cancellationToken)
            ?? throw new ResourceNotFoundException(nameof(Submission));

        // Read access implies being either the owning Editor or the assigned Reviewer, and nobody can be both.
        var isOwner = model.Submission.EditorId == currentUser.Id;
        var actions = (isOwner ? EditorActions : ReviewerActions).Where(action => IsAvailable(model, action)).ToList();

        return model.ToDetailsDto(isOwner ? model.DraftDocument : null, actions);
    }

    private static bool IsAvailable(SubmissionReadModel model, WorkflowAction action) =>
        SubmissionStateMachine.IsAllowed(model.Submission.Status, action)
        && (action != WorkflowAction.SubmitForReview
            || (model.DraftDocument is not null && model.Submission.AssignedReviewerId is not null));
}
