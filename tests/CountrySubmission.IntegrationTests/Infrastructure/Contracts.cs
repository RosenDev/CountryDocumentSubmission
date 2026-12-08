namespace CountrySubmission.IntegrationTests.Infrastructure;

// Written separately from the production DTOs on purpose: renaming a JSON property must break a test.

public sealed record SubmissionBody(
    Guid Id,
    Guid CountryId,
    string Status,
    string? CurrentStep,
    Guid EditorId,
    Guid? AssignedReviewerId,
    Guid? CurrentDecisionAttemptId,
    Guid? ApprovedSnapshotId,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    DraftBody? DraftDocument,
    DistributionBody? Distribution,
    string[]? AvailableActions);

public sealed record DraftBody(string FileName, string ContentType, int FileSize, Guid UpdatedBy, DateTimeOffset UpdatedAt);

public sealed record DistributionBody(
    Guid Id,
    Guid RecipientId,
    string RecipientName,
    Guid ApprovedSnapshotId,
    Guid CompletedBy,
    DateTimeOffset CompletedAt);

public sealed record SnapshotBody(
    Guid Id,
    int Version,
    string FileName,
    string ContentType,
    int FileSize,
    string ContentHash,
    bool IsApproved,
    Guid CreatedBy,
    DateTimeOffset CreatedAt);

public sealed record AttemptBody(
    Guid Id,
    int AttemptNumber,
    Guid SnapshotId,
    Guid AssignedReviewerId,
    Guid SubmittedBy,
    DateTimeOffset SubmittedAt,
    string Outcome,
    Guid? DecidedBy,
    DateTimeOffset? DecidedAt,
    string? ReturnReason);

public sealed record AuditBody(
    Guid Id,
    int Sequence,
    Guid ActorId,
    string ActorName,
    string Action,
    string? PreviousStatus,
    string NewStatus,
    Guid? SnapshotId,
    Guid? DecisionAttemptId,
    DateTimeOffset OccurredAt,
    Dictionary<string, string> Details);

public sealed record PageBody<T>(T[] Items, int Page, int PageSize, int TotalCount);

public sealed record NamedBody(Guid Id, string DisplayName);

public sealed record ProblemBody(int Status, string Title, string? Detail, string Code, string? TraceId);
