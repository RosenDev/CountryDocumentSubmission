using CountrySubmission.Submissions.Contracts.Models;
using CountrySubmission.Submissions.Domain;
using CountrySubmission.Submissions.Infrastructure.Repositories;
using CountrySubmission.Submissions.Services;

namespace CountrySubmission.Submissions;

/// <summary>
/// Maps entities to response models, for commands and queries alike. Drafts and snapshots are missing on purpose:
/// the read repository projects them in SQL, so that listing them never loads document content.
/// </summary>
internal static class EntityMappingExtensions
{
    public static SubmissionDto ToDto(this Submission submission) => new()
    {
        Id = submission.Id,
        CountryId = submission.CountryId,
        Status = submission.Status,
        CurrentStep = SubmissionStateMachine.CurrentStep(submission.Status),
        EditorId = submission.EditorId,
        AssignedReviewerId = submission.AssignedReviewerId,
        CurrentDecisionAttemptId = submission.CurrentDecisionAttemptId,
        ApprovedSnapshotId = submission.ApprovedSnapshotId,
        CreatedAt = submission.CreatedAt,
        UpdatedAt = submission.UpdatedAt
    };

    public static SubmissionDetailsDto ToDetailsDto(
        this SubmissionReadModel model,
        DraftDocumentDto? visibleDraft,
        IReadOnlyList<WorkflowAction> availableActions) => new()
        {
            Id = model.Submission.Id,
            CountryId = model.Submission.CountryId,
            Status = model.Submission.Status,
            CurrentStep = model.Submission.CurrentStep,
            EditorId = model.Submission.EditorId,
            AssignedReviewerId = model.Submission.AssignedReviewerId,
            CurrentDecisionAttemptId = model.Submission.CurrentDecisionAttemptId,
            ApprovedSnapshotId = model.Submission.ApprovedSnapshotId,
            CreatedAt = model.Submission.CreatedAt,
            UpdatedAt = model.Submission.UpdatedAt,
            DraftDocument = visibleDraft,
            Distribution = model.Distribution,
            AvailableActions = availableActions
        };

    public static DecisionAttemptDto ToDto(this DecisionAttempt attempt) => new(
        attempt.Id,
        attempt.AttemptNumber,
        attempt.SnapshotId,
        attempt.AssignedReviewerId,
        attempt.SubmittedBy,
        attempt.SubmittedAt,
        attempt.Outcome,
        attempt.DecidedBy,
        attempt.DecidedAt,
        attempt.ReturnReason);

    public static AuditEntryDto ToDto(this AuditEntry entry, string actorName) => new(
        entry.Id,
        entry.Sequence,
        entry.ActorId,
        actorName,
        entry.Action,
        entry.PreviousStatus,
        entry.NewStatus,
        entry.SnapshotId,
        entry.DecisionAttemptId,
        entry.OccurredAt,
        entry.Details);
}
