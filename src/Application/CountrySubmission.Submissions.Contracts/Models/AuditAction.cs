namespace CountrySubmission.Submissions.Contracts.Models;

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
    WithdrawnFromReview,
    DistributionCompleted
}
