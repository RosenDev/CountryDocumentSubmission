namespace CountrySubmission.Submissions.Contracts.Models;

/// <summary>Everything a user can do to an existing submission.</summary>
public enum WorkflowAction
{
    UploadDocument,
    AssignReviewer,
    SubmitForReview,
    Approve,
    ReturnForRevision,
    CompleteDistribution
}
