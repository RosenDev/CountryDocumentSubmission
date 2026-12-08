using CountrySubmission.Submissions.Contracts.Models;

namespace CountrySubmission.Submissions.Domain;

/// <summary>One successful workflow action, created by <see cref="Submission"/> together with the change.</summary>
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

    /// <summary>1, 2, 3… within the submission. Gives a total order even when timestamps are equal.</summary>
    public int Sequence { get; private set; }

    public Guid ActorId { get; private set; }

    public AuditAction Action { get; private set; }

    /// <summary><c>null</c> only for the creation entry.</summary>
    public SubmissionStatus? PreviousStatus { get; private set; }

    public SubmissionStatus NewStatus { get; private set; }

    public Guid? SnapshotId { get; private set; }

    public Guid? DecisionAttemptId { get; private set; }

    public DateTimeOffset OccurredAt { get; private set; }

    /// <summary>Action-specific facts such as the return reason or recipient. Never document content.</summary>
    public IReadOnlyDictionary<string, string> Details { get; private set; } = new Dictionary<string, string>();
}
