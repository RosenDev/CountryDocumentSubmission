using CountrySubmission.Application.Abstractions;
using CountrySubmission.Application.Common;
using CountrySubmission.Domain.Enums;
using CountrySubmission.Domain.Workflow;

namespace CountrySubmission.Application.Features.Submissions.Queries;

public sealed record GetSubmissionQuery(Guid SubmissionId);

public sealed record DraftDocumentDto(
    string FileName,
    string ContentType,
    int FileSize,
    Guid UpdatedBy,
    DateTimeOffset UpdatedAt);

public sealed record DistributionDto(
    Guid Id,
    Guid RecipientId,
    string RecipientName,
    Guid ApprovedSnapshotId,
    Guid CompletedBy,
    DateTimeOffset CompletedAt);

/// <summary>What the read store returns; the same for every reader.</summary>
public sealed record SubmissionReadModel(
    SubmissionSummary Submission,
    DraftDocumentDto? DraftDocument,
    DistributionDto? Distribution);

/// <summary>The summary plus step details and what the current user can do next.</summary>
public sealed record SubmissionDetails : SubmissionSummary
{
    public SubmissionDetails(
        SubmissionReadModel model,
        DraftDocumentDto? draftDocument,
        IReadOnlyList<WorkflowAction> availableActions)
        : base(model.Submission)
    {
        DraftDocument = draftDocument;
        Distribution = model.Distribution;
        AvailableActions = availableActions;
    }

    /// <summary>Metadata of the working document. Visible to the owning Editor only.</summary>
    public DraftDocumentDto? DraftDocument { get; }

    /// <summary>The completed distribution step, if any.</summary>
    public DistributionDto? Distribution { get; }

    /// <summary>What the current user can do now, given their relation to the submission and its status.</summary>
    public IReadOnlyList<WorkflowAction> AvailableActions { get; }
}

public sealed class GetSubmissionHandler(
    SubmissionAccess access,
    ISubmissionReadStore readStore,
    ICurrentUser currentUser)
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

    public async Task<SubmissionDetails> HandleAsync(GetSubmissionQuery query, CancellationToken cancellationToken)
    {
        await access.AuthorizeReadAsync(query.SubmissionId, SubmissionOperation.Read, cancellationToken);

        var model = await readStore.FindDetailsAsync(query.SubmissionId, cancellationToken)
            ?? throw new ResourceNotFoundException("Submission");

        // Read access implies being either the owning Editor or the assigned Reviewer, and nobody can be both.
        var isOwner = model.Submission.EditorId == currentUser.Id;
        var actions = (isOwner ? EditorActions : ReviewerActions).Where(action => IsAvailable(model, action)).ToList();

        return new SubmissionDetails(model, isOwner ? model.DraftDocument : null, actions);
    }

    private static bool IsAvailable(SubmissionReadModel model, WorkflowAction action) =>
        SubmissionStateMachine.IsAllowed(model.Submission.Status, action)
        && (action != WorkflowAction.SubmitForReview
            || (model.DraftDocument is not null && model.Submission.AssignedReviewerId is not null));
}
