using CountrySubmission.Domain.Entities;

namespace CountrySubmission.Application.Common;

public enum SubmissionOperation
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

public enum CountryOperation
{
    CreateSubmission,
    ListReviewers,
    ListRecipients
}

/// <summary>The facts about a submission that authorization depends on.</summary>
public sealed record SubmissionResource(Guid SubmissionId, Guid CountryId, Guid EditorId, Guid? AssignedReviewerId)
{
    public static SubmissionResource From(Submission submission) =>
        new(submission.Id, submission.CountryId, submission.EditorId, submission.AssignedReviewerId);
}

public sealed record CountryResource(Guid CountryId);
