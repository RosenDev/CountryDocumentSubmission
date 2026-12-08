using CountrySubmission.Domain.Entities;
using CountrySubmission.Domain.Enums;
using CountrySubmission.Domain.Workflow;

namespace CountrySubmission.Application.Features.Submissions;

/// <summary>Workflow state of a submission. Returned by every command and by the list.</summary>
public record SubmissionSummary(
    Guid Id,
    Guid CountryId,
    SubmissionStatus Status,
    Guid EditorId,
    Guid? AssignedReviewerId,
    Guid? CurrentDecisionAttemptId,
    Guid? ApprovedSnapshotId,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt)
{
    public WorkflowStep? CurrentStep => SubmissionStateMachine.CurrentStep(Status);

    public static SubmissionSummary From(Submission submission) => new(
        submission.Id,
        submission.CountryId,
        submission.Status,
        submission.EditorId,
        submission.AssignedReviewerId,
        submission.CurrentDecisionAttemptId,
        submission.ApprovedSnapshotId,
        submission.CreatedAt,
        submission.UpdatedAt);
}
