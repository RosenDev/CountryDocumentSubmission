namespace CountrySubmission.Domain.Enums;

public enum AuditAction
{
    SubmissionCreated,
    DocumentUploaded,
    DocumentReplaced,
    ReviewerAssigned,
    ReviewerReassigned,
    SubmittedForReview,
    ResubmittedForReview,
    Approved,
    ReturnedForRevision,
    DistributionCompleted
}
