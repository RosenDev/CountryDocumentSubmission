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
    Approve,
    Return,
    CompleteDistribution
}
