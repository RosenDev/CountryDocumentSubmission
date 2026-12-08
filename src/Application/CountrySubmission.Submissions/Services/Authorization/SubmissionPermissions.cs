using CountrySubmission.Submissions.Contracts.Models;
using CountrySubmission.Submissions.Domain;

namespace CountrySubmission.Submissions.Services.Authorization;

internal static class SubmissionPermissions
{
    public static CountryRole GetRole(Guid userId, Guid? assignedReviewerId) =>
        userId == assignedReviewerId ? CountryRole.Reviewer : CountryRole.Editor;

    public static bool IsPermitted(CountryRole role, SubmissionOperation operation) => operation switch
    {
        SubmissionOperation.Read
            or SubmissionOperation.ReadSnapshots
            or SubmissionOperation.DownloadSnapshot
            or SubmissionOperation.ReadDecisionAttempts
            or SubmissionOperation.ReadAudit => true,

        SubmissionOperation.ReadDraftDocument
            or SubmissionOperation.UpdateDocument
            or SubmissionOperation.AssignReviewer
            or SubmissionOperation.Submit
            or SubmissionOperation.Withdraw
            or SubmissionOperation.CompleteDistribution => role == CountryRole.Editor,

        SubmissionOperation.Approve
            or SubmissionOperation.Return => role == CountryRole.Reviewer,

        _ => false
    };

    public static bool IsPermitted(CountryRole role, WorkflowAction action) =>
        IsPermitted(role, ToOperation(action));

    private static SubmissionOperation ToOperation(WorkflowAction action) => action switch
    {
        WorkflowAction.UploadDocument => SubmissionOperation.UpdateDocument,
        WorkflowAction.AssignReviewer => SubmissionOperation.AssignReviewer,
        WorkflowAction.SubmitForReview => SubmissionOperation.Submit,
        WorkflowAction.Approve => SubmissionOperation.Approve,
        WorkflowAction.ReturnForRevision => SubmissionOperation.Return,
        WorkflowAction.WithdrawFromReview => SubmissionOperation.Withdraw,
        WorkflowAction.CompleteDistribution => SubmissionOperation.CompleteDistribution,
        _ => throw new ArgumentOutOfRangeException(nameof(action), action, "Unknown workflow action.")
    };
}
