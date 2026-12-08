namespace CountrySubmission.Submissions.Contracts.Models;

public enum WorkflowAction
{
    UploadDocument,
    AssignReviewer,
    SubmitForReview,
    Approve,
    ReturnForRevision,
    WithdrawFromReview,
    CompleteDistribution
}
