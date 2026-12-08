namespace CountrySubmission.Submissions.Contracts.Models;

/// <summary>Workflow state of a submission. Returned by every command and by the list.</summary>
public record SubmissionDto
{
    public required Guid Id { get; init; }

    public required Guid CountryId { get; init; }

    public required SubmissionStatus Status { get; init; }

    /// <summary>The step awaiting action, or null once the whole process is complete.</summary>
    public required WorkflowStep? CurrentStep { get; init; }

    public required Guid EditorId { get; init; }

    public required Guid? AssignedReviewerId { get; init; }

    public required Guid? CurrentDecisionAttemptId { get; init; }

    public required Guid? ApprovedSnapshotId { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public required DateTimeOffset UpdatedAt { get; init; }
}
