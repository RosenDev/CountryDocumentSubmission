namespace CountrySubmission.Submissions.Services.Authorization;

internal enum SubmissionOperation
{
    Read,
    ReadDraftDocument,
    ReadSnapshots,
    DownloadSnapshot,
    ReadDecisionAttempts,
    ReadAudit,
    UpdateDocument,
    AssignReviewer,
    Submit,
    Withdraw,
    Approve,
    Return,
    CompleteDistribution
}
