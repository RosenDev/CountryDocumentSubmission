using CountrySubmission.Submissions.Contracts.Models;

namespace CountrySubmission.Submissions.Domain;

internal sealed class AuditEntry : IAppendOnly
{
    private AuditEntry()
    {
    }

    internal AuditEntry(
        Guid submissionId,
        int sequence,
        Guid actorId,
        AuditAction action,
        SubmissionStatus? previousStatus,
        SubmissionStatus newStatus,
        DateTimeOffset occurredAt,
        Guid? snapshotId,
        Guid? decisionAttemptId,
        IReadOnlyDictionary<string, string> details)
    {
        Id = Guid.CreateVersion7();
        SubmissionId = submissionId;
        Sequence = sequence;
        ActorId = actorId;
        Action = action;
        PreviousStatus = previousStatus;
        NewStatus = newStatus;
        OccurredAt = occurredAt;
        SnapshotId = snapshotId;
        DecisionAttemptId = decisionAttemptId;
        Details = details;
    }

    public Guid Id { get; private set; }

    public Guid SubmissionId { get; private set; }

    public int Sequence { get; private set; }

    public Guid ActorId { get; private set; }

    public AuditAction Action { get; private set; }

    public SubmissionStatus? PreviousStatus { get; private set; }

    public SubmissionStatus NewStatus { get; private set; }

    public Guid? SnapshotId { get; private set; }

    public Guid? DecisionAttemptId { get; private set; }

    public DateTimeOffset OccurredAt { get; private set; }

    public IReadOnlyDictionary<string, string> Details { get; private set; } = new Dictionary<string, string>();
}
