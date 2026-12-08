namespace CountrySubmission.Submissions.Contracts.Models;

public sealed record DecisionAttemptDto(
    Guid Id,
    int AttemptNumber,
    Guid SnapshotId,
    Guid AssignedReviewerId,
    Guid SubmittedBy,
    DateTimeOffset SubmittedAt,
    DecisionOutcome Outcome,
    Guid? DecidedBy,
    DateTimeOffset? DecidedAt,
    string? ReturnReason);
