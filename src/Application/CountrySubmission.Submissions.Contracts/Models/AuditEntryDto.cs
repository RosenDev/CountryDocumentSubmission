namespace CountrySubmission.Submissions.Contracts.Models;

public sealed record AuditEntryDto(
    Guid Id,
    int Sequence,
    Guid ActorId,
    string ActorName,
    AuditAction Action,
    SubmissionStatus? PreviousStatus,
    SubmissionStatus NewStatus,
    Guid? SnapshotId,
    Guid? DecisionAttemptId,
    DateTimeOffset OccurredAt,
    IReadOnlyDictionary<string, string> Details);
