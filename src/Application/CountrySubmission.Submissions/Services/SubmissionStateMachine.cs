using CountrySubmission.Submissions.Contracts.Models;
using CountrySubmission.Submissions.Domain.Exceptions;

namespace CountrySubmission.Submissions.Services;

internal static class SubmissionStateMachine
{
    private static readonly Dictionary<(SubmissionStatus, WorkflowAction), SubmissionStatus> Transitions = new()
    {
        [(SubmissionStatus.Draft, WorkflowAction.UploadDocument)] = SubmissionStatus.Draft,
        [(SubmissionStatus.Draft, WorkflowAction.AssignReviewer)] = SubmissionStatus.Draft,
        [(SubmissionStatus.Draft, WorkflowAction.SubmitForReview)] = SubmissionStatus.PendingReview,

        [(SubmissionStatus.PendingReview, WorkflowAction.Approve)] = SubmissionStatus.Approved,
        [(SubmissionStatus.PendingReview, WorkflowAction.ReturnForRevision)] = SubmissionStatus.ReturnedForRevision,
        [(SubmissionStatus.PendingReview, WorkflowAction.WithdrawFromReview)] = SubmissionStatus.Draft,

        [(SubmissionStatus.ReturnedForRevision, WorkflowAction.UploadDocument)] = SubmissionStatus.ReturnedForRevision,
        [(SubmissionStatus.ReturnedForRevision, WorkflowAction.AssignReviewer)] = SubmissionStatus.ReturnedForRevision,
        [(SubmissionStatus.ReturnedForRevision, WorkflowAction.SubmitForReview)] = SubmissionStatus.PendingReview,

        [(SubmissionStatus.Approved, WorkflowAction.CompleteDistribution)] = SubmissionStatus.Completed
    };

    public static bool IsAllowed(SubmissionStatus status, WorkflowAction action) =>
        Transitions.ContainsKey((status, action));

    public static SubmissionStatus Next(SubmissionStatus status, WorkflowAction action) =>
        Transitions.TryGetValue((status, action), out var next)
            ? next
            : throw new InvalidWorkflowTransitionException(status, action);

    public static WorkflowStep? CurrentStep(SubmissionStatus status) => status switch
    {
        SubmissionStatus.Draft or SubmissionStatus.PendingReview or SubmissionStatus.ReturnedForRevision
            => WorkflowStep.CountryDecision,
        SubmissionStatus.Approved => WorkflowStep.CountryDistribution,
        SubmissionStatus.Completed => null,
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Unknown submission status.")
    };
}
