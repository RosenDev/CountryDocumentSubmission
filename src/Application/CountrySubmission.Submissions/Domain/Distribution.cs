namespace CountrySubmission.Submissions.Domain;

internal sealed class Distribution : IAppendOnly
{
    private Distribution()
    {
    }

    internal Distribution(
        Guid submissionId,
        Guid recipientId,
        Guid approvedSnapshotId,
        Guid completedBy,
        DateTimeOffset completedAt)
    {
        Id = Guid.CreateVersion7();
        SubmissionId = submissionId;
        RecipientId = recipientId;
        ApprovedSnapshotId = approvedSnapshotId;
        CompletedBy = completedBy;
        CompletedAt = completedAt;
    }

    public Guid Id { get; private set; }

    public Guid SubmissionId { get; private set; }

    public Guid RecipientId { get; private set; }

    public Guid ApprovedSnapshotId { get; private set; }

    public Guid CompletedBy { get; private set; }

    public DateTimeOffset CompletedAt { get; private set; }
}
