namespace CountrySubmission.Submissions.Domain;

/// <summary>Names used in <see cref="AuditEntry.Details"/>. Stored in the database, so they must stay stable.</summary>
internal static class AuditDetailKeys
{
    public const string FileName = "fileName";
    public const string FileSize = "fileSize";
    public const string ReviewerId = "reviewerId";
    public const string PreviousReviewerId = "previousReviewerId";
    public const string SnapshotVersion = "snapshotVersion";
    public const string Reason = "reason";
    public const string RecipientId = "recipientId";
    public const string RecipientName = "recipientName";
}
