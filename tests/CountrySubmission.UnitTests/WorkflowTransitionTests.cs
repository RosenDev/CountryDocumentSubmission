using CountrySubmission.Submissions.Contracts.Models;
using CountrySubmission.Submissions.Domain;
using CountrySubmission.Submissions.Domain.Exceptions;
using CountrySubmission.Submissions.Services;
using static CountrySubmission.UnitTests.SubmissionBuilder;

namespace CountrySubmission.UnitTests;

public sealed class WorkflowTransitionTests
{
    private static readonly Dictionary<(SubmissionStatus, WorkflowAction), SubmissionStatus> Expected = new()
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

    public static TheoryData<SubmissionStatus, WorkflowAction> AllCombinations()
    {
        var data = new TheoryData<SubmissionStatus, WorkflowAction>();
        foreach (var status in Enum.GetValues<SubmissionStatus>())
        {
            foreach (var action in Enum.GetValues<WorkflowAction>())
            {
                data.Add(status, action);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(AllCombinations))]
    public void Only_the_documented_transitions_are_possible(SubmissionStatus status, WorkflowAction action)
    {
        var submission = InStatus(status);
        var tokenBefore = submission.ConcurrencyToken;
        var auditBefore = submission.AuditEntries.Count;

        if (Expected.TryGetValue((status, action), out var expectedStatus))
        {
            Perform(submission, action);

            Assert.Equal(expectedStatus, submission.Status);
            Assert.NotEqual(tokenBefore, submission.ConcurrencyToken);
            var entry = submission.AuditEntries.Last();
            Assert.Equal(auditBefore + 1, entry.Sequence);
            Assert.Equal(status, entry.PreviousStatus);
            Assert.Equal(expectedStatus, entry.NewStatus);
        }
        else
        {
            var exception = Assert.Throws<InvalidWorkflowTransitionException>(() => Perform(submission, action));

            Assert.Equal(SubmissionErrorCodes.InvalidWorkflowTransition, exception.Code);
            Assert.Equal(status, submission.Status);
            Assert.Equal(tokenBefore, submission.ConcurrencyToken);
            Assert.Equal(auditBefore, submission.AuditEntries.Count);
        }

        Assert.Equal(Expected.ContainsKey((status, action)), SubmissionStateMachine.IsAllowed(status, action));
    }

    [Theory]
    [InlineData(SubmissionStatus.Draft, WorkflowStep.CountryDecision)]
    [InlineData(SubmissionStatus.PendingReview, WorkflowStep.CountryDecision)]
    [InlineData(SubmissionStatus.ReturnedForRevision, WorkflowStep.CountryDecision)]
    [InlineData(SubmissionStatus.Approved, WorkflowStep.CountryDistribution)]
    [InlineData(SubmissionStatus.Completed, null)]
    public void Each_status_belongs_to_one_of_the_two_fixed_steps(SubmissionStatus status, WorkflowStep? step) =>
        Assert.Equal(step, SubmissionStateMachine.CurrentStep(status));

    private static void Perform(Submission submission, WorkflowAction action)
    {
        var attemptId = submission.CurrentDecisionAttemptId ?? Guid.NewGuid();
        switch (action)
        {
            case WorkflowAction.UploadDocument:
                submission.UploadDocument(Editor, File("new"), Now);
                break;
            case WorkflowAction.AssignReviewer:
                submission.AssignReviewer(Editor, OtherReviewer, OtherReviewerRole, Now);
                break;
            case WorkflowAction.SubmitForReview:
                submission.SubmitForReview(Editor, ReviewerRole, Now);
                break;
            case WorkflowAction.Approve:
                submission.Approve(Reviewer, attemptId, Now);
                break;
            case WorkflowAction.ReturnForRevision:
                submission.ReturnForRevision(Reviewer, attemptId, "Fix it", Now);
                break;
            case WorkflowAction.WithdrawFromReview:
                submission.WithdrawFromReview(Editor, Now);
                break;
            case WorkflowAction.CompleteDistribution:
                submission.CompleteDistribution(Editor, LocalRecipient, Now);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(action), action, null);
        }
    }
}
