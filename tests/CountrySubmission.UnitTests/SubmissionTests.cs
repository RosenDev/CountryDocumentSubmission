using CountrySubmission.Common.Infrastructure.Exceptions;
using CountrySubmission.Submissions.Contracts.Models;
using CountrySubmission.Submissions.Domain;
using CountrySubmission.Submissions.Domain.Exceptions;
using static CountrySubmission.UnitTests.SubmissionBuilder;

namespace CountrySubmission.UnitTests;

public sealed class SubmissionTests
{
    [Fact]
    public void New_submission_is_an_audited_empty_draft()
    {
        var submission = Submission.Create(CountryId, Editor, Now);

        Assert.Equal(SubmissionStatus.Draft, submission.Status);
        Assert.Equal(CountryId, submission.CountryId);
        Assert.Equal(Editor, submission.EditorId);
        Assert.Equal(Now, submission.CreatedAt);
        Assert.Null(submission.DraftDocument);
        Assert.Null(submission.AssignedReviewerId);
        Assert.Null(submission.CurrentDecisionAttemptId);
        Assert.Null(submission.ApprovedSnapshotId);
        Assert.NotEqual(Guid.Empty, submission.ConcurrencyToken);

        var entry = Assert.Single(submission.AuditEntries);
        Assert.Equal(AuditAction.SubmissionCreated, entry.Action);
        Assert.Null(entry.PreviousStatus);
    }

    [Fact]
    public void Creation_requires_a_country_and_an_editor()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Submission.Create(Guid.Empty, Editor, Now));
        Assert.Throws<ArgumentOutOfRangeException>(() => Submission.Create(CountryId, Guid.Empty, Now));
    }

    [Fact]
    public void First_upload_and_replacement_are_audited_differently()
    {
        var submission = Draft();

        submission.UploadDocument(Editor, File("A", "first.pdf"), Now);
        submission.UploadDocument(Editor, File("B", "second.pdf"), Now);

        Assert.Equal("second.pdf", submission.DraftDocument!.FileName);
        Assert.Equal(TestDocuments.Pdf("B"), submission.DraftDocument.GetContent());
        Assert.Equal(
            [AuditAction.SubmissionCreated, AuditAction.DocumentUploaded, AuditAction.DocumentReplaced],
            submission.AuditEntries.Select(e => e.Action));
    }

    [Fact]
    public void Submitting_without_a_document_is_rejected()
    {
        var submission = Draft();
        submission.AssignReviewer(Editor, Reviewer, ReviewerRole, Now);

        AssertRule(SubmissionErrorCodes.DocumentRequired, () => submission.SubmitForReview(Editor, ReviewerRole, Now));
        Assert.Equal(SubmissionStatus.Draft, submission.Status);
        Assert.Empty(submission.Snapshots);
    }

    [Fact]
    public void Submitting_without_a_reviewer_is_rejected()
    {
        var submission = Draft();
        submission.UploadDocument(Editor, File(), Now);

        AssertRule(SubmissionErrorCodes.ReviewerRequired, () => submission.SubmitForReview(Editor, null, Now));
        Assert.Equal(SubmissionStatus.Draft, submission.Status);
    }

    [Fact]
    public void Submitting_creates_a_snapshot_and_a_pending_attempt()
    {
        var submission = ReadyToSubmit();

        submission.SubmitForReview(Editor, ReviewerRole, Now);

        var snapshot = Assert.Single(submission.Snapshots);
        Assert.Equal(1, snapshot.Version);
        Assert.Equal(TestDocuments.Pdf("A"), snapshot.GetContent());

        var attempt = Assert.Single(submission.DecisionAttempts);
        Assert.Equal(1, attempt.AttemptNumber);
        Assert.Equal(snapshot.Id, attempt.SnapshotId);
        Assert.Equal(Reviewer, attempt.AssignedReviewerId);
        Assert.Equal(DecisionOutcome.Pending, attempt.Outcome);
        Assert.Equal(attempt.Id, submission.CurrentDecisionAttemptId);

        var entry = submission.AuditEntries.Last();
        Assert.Equal(AuditAction.SubmittedForReview, entry.Action);
        Assert.Equal(snapshot.Id, entry.SnapshotId);
        Assert.Equal(attempt.Id, entry.DecisionAttemptId);
    }

    [Fact]
    public void Resubmitting_unchanged_content_still_creates_a_new_snapshot_and_attempt()
    {
        var submission = InStatus(SubmissionStatus.ReturnedForRevision);

        submission.SubmitForReview(Editor, ReviewerRole, Now);

        Assert.Equal([1, 2], submission.Snapshots.Select(s => s.Version));
        Assert.Equal([1, 2], submission.DecisionAttempts.Select(a => a.AttemptNumber));
        Assert.Single(submission.Snapshots.Select(s => s.ContentHash).Distinct());
        Assert.Equal(AuditAction.ResubmittedForReview, submission.AuditEntries.Last().Action);
    }

    [Fact]
    public void Revising_the_draft_leaves_earlier_snapshots_and_attempts_untouched()
    {
        var submission = InStatus(SubmissionStatus.ReturnedForRevision);
        var firstSnapshot = submission.Snapshots.Single();
        var firstHash = firstSnapshot.ContentHash;

        submission.UploadDocument(Editor, File("B", "revised.pdf"), Now);
        submission.AssignReviewer(Editor, OtherReviewer, OtherReviewerRole, Now);
        submission.SubmitForReview(Editor, OtherReviewerRole, Now);

        Assert.Equal(TestDocuments.Pdf("A"), firstSnapshot.GetContent());
        Assert.Equal("decision.pdf", firstSnapshot.FileName);
        Assert.Equal(firstHash, firstSnapshot.ContentHash);

        var firstAttempt = submission.DecisionAttempts.First();
        Assert.Equal(DecisionOutcome.Returned, firstAttempt.Outcome);
        Assert.Equal("Fix it", firstAttempt.ReturnReason);
        Assert.Equal(Reviewer, firstAttempt.AssignedReviewerId);
        Assert.Equal(OtherReviewer, submission.DecisionAttempts.Last().AssignedReviewerId);
    }

    [Fact]
    public void Approval_pins_the_snapshot_of_the_current_attempt()
    {
        var submission = InStatus(SubmissionStatus.ReturnedForRevision);
        submission.UploadDocument(Editor, File("B"), Now);
        submission.SubmitForReview(Editor, ReviewerRole, Now);

        submission.Approve(Reviewer, submission.CurrentDecisionAttemptId!.Value, Now.AddHours(1));

        Assert.Equal(submission.Snapshots.Last().Id, submission.ApprovedSnapshotId);
        var attempt = submission.DecisionAttempts.Last();
        Assert.Equal(DecisionOutcome.Approved, attempt.Outcome);
        Assert.Equal(Reviewer, attempt.DecidedBy);
        Assert.Equal(Now.AddHours(1), attempt.DecidedAt);
        Assert.Null(attempt.ReturnReason);
    }

    [Fact]
    public void Deciding_on_an_outdated_attempt_is_rejected()
    {
        var submission = InStatus(SubmissionStatus.ReturnedForRevision);
        var outdated = submission.CurrentDecisionAttemptId!.Value;
        submission.SubmitForReview(Editor, ReviewerRole, Now);

        AssertRule(SubmissionErrorCodes.DecisionAttemptMismatch, () => submission.Approve(Reviewer, outdated, Now));
        AssertRule(
            SubmissionErrorCodes.DecisionAttemptMismatch,
            () => submission.ReturnForRevision(Reviewer, outdated, "Reason", Now));
        Assert.Equal(SubmissionStatus.PendingReview, submission.Status);
        Assert.Null(submission.ApprovedSnapshotId);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \t\n ")]
    [InlineData("contains \0 NUL")]
    public void Return_requires_a_usable_reason(string? reason)
    {
        var submission = InStatus(SubmissionStatus.PendingReview);

        var exception = Assert.Throws<InvalidInputException>(() =>
            submission.ReturnForRevision(Reviewer, submission.CurrentDecisionAttemptId!.Value, reason!, Now));

        Assert.Equal(SubmissionErrorCodes.ReturnReasonInvalid, exception.Code);
        Assert.Equal(SubmissionStatus.PendingReview, submission.Status);
        Assert.Equal(DecisionOutcome.Pending, submission.DecisionAttempts.Single().Outcome);
    }

    [Fact]
    public void Return_reason_is_limited_to_2000_characters_and_trimmed()
    {
        var tooLong = InStatus(SubmissionStatus.PendingReview);
        Assert.Throws<InvalidInputException>(() =>
            tooLong.ReturnForRevision(Reviewer, tooLong.CurrentDecisionAttemptId!.Value, new string('x', 2001), Now));

        var longest = InStatus(SubmissionStatus.PendingReview);
        longest.ReturnForRevision(Reviewer, longest.CurrentDecisionAttemptId!.Value, $"  {new string('x', 2000)}\n", Now);

        Assert.Equal(new string('x', 2000), longest.DecisionAttempts.Single().ReturnReason);
        Assert.Equal(new string('x', 2000), longest.AuditEntries.Last().Details["reason"]);
    }

    [Fact]
    public void Distribution_references_the_approved_snapshot()
    {
        var submission = InStatus(SubmissionStatus.Approved);

        submission.CompleteDistribution(Editor, LocalRecipient, Now);

        Assert.Equal(SubmissionStatus.Completed, submission.Status);
        Assert.Equal(submission.ApprovedSnapshotId, submission.Distribution!.ApprovedSnapshotId);
        Assert.Equal(LocalRecipient.Id, submission.Distribution.RecipientId);
        Assert.Equal(Editor, submission.Distribution.CompletedBy);
        Assert.Equal(submission.Snapshots.Single().Id, submission.ApprovedSnapshotId);
    }

    [Fact]
    public void Distribution_requires_a_recipient_in_the_same_country()
    {
        var submission = InStatus(SubmissionStatus.Approved);
        var foreign = new Recipient(Guid.NewGuid(), OtherCountryId, "Elsewhere");

        AssertRule(SubmissionErrorCodes.RecipientNotEligible, () => submission.CompleteDistribution(Editor, null, Now));
        AssertRule(SubmissionErrorCodes.RecipientNotEligible, () => submission.CompleteDistribution(Editor, foreign, Now));
        Assert.Equal(SubmissionStatus.Approved, submission.Status);
        Assert.Null(submission.Distribution);
    }

    [Fact]
    public void Only_an_eligible_reviewer_can_be_assigned()
    {
        var submission = Draft();

        void Assign(Guid reviewerId, UserCountryRole? role) => AssertRule(
            SubmissionErrorCodes.ReviewerNotEligible,
            () => submission.AssignReviewer(Editor, reviewerId, role, Now));

        Assign(Reviewer, null);
        Assign(Reviewer, new UserCountryRole(Reviewer, OtherCountryId, CountryRole.Reviewer));
        Assign(Reviewer, new UserCountryRole(Reviewer, CountryId, CountryRole.Editor));
        Assign(Reviewer, OtherReviewerRole);
        Assign(Editor, new UserCountryRole(Editor, CountryId, CountryRole.Reviewer));
        Assert.Null(submission.AssignedReviewerId);
    }

    [Fact]
    public void Reviewer_who_lost_the_role_since_assignment_blocks_submission()
    {
        var submission = ReadyToSubmit();

        AssertRule(SubmissionErrorCodes.ReviewerNotEligible, () => submission.SubmitForReview(Editor, null, Now));
        Assert.Equal(SubmissionStatus.Draft, submission.Status);
    }

    [Fact]
    public void Assigning_the_same_reviewer_again_changes_nothing()
    {
        var submission = ReadyToSubmit();
        var token = submission.ConcurrencyToken;
        var auditCount = submission.AuditEntries.Count;

        submission.AssignReviewer(Editor, Reviewer, ReviewerRole, Now.AddDays(1));

        Assert.Equal(token, submission.ConcurrencyToken);
        Assert.Equal(auditCount, submission.AuditEntries.Count);
    }

    [Fact]
    public void Changing_the_reviewer_records_both_people()
    {
        var submission = ReadyToSubmit();

        submission.AssignReviewer(Editor, OtherReviewer, OtherReviewerRole, Now);

        var entry = submission.AuditEntries.Last();
        Assert.Equal(AuditAction.ReviewerReassigned, entry.Action);
        Assert.Equal(OtherReviewer.ToString(), entry.Details["reviewerId"]);
        Assert.Equal(Reviewer.ToString(), entry.Details["previousReviewerId"]);
    }

    [Fact]
    public void Several_editors_can_work_on_the_same_submission()
    {
        var submission = Draft();

        submission.UploadDocument(OtherEditor, File(), Now);
        submission.AssignReviewer(Editor, Reviewer, ReviewerRole, Now);
        submission.SubmitForReview(OtherEditor, ReviewerRole, Now);

        Assert.Equal([Editor, OtherEditor], submission.ContributorIds);
        Assert.Equal(OtherEditor, submission.DecisionAttempts.Single().SubmittedBy);
    }

    [Fact]
    public void Nobody_reviews_a_submission_they_have_worked_on()
    {
        var otherEditorAsReviewer = new UserCountryRole(OtherEditor, CountryId, CountryRole.Reviewer);
        var submission = Draft();

        AssertRule(
            SubmissionErrorCodes.ReviewerNotEligible,
            () => submission.AssignReviewer(OtherEditor, OtherEditor, otherEditorAsReviewer, Now));

        submission.UploadDocument(OtherEditor, File(), Now);
        AssertRule(
            SubmissionErrorCodes.ReviewerNotEligible,
            () => submission.AssignReviewer(Editor, OtherEditor, otherEditorAsReviewer, Now));
        Assert.Null(submission.AssignedReviewerId);
    }

    [Fact]
    public void Assigned_reviewer_cannot_act_as_an_editor()
    {
        var draft = ReadyToSubmit();
        var pending = InStatus(SubmissionStatus.PendingReview);
        var approved = InStatus(SubmissionStatus.Approved);

        Assert.Throws<AccessDeniedException>(() => draft.UploadDocument(Reviewer, File(), Now));
        Assert.Throws<AccessDeniedException>(() => draft.AssignReviewer(Reviewer, OtherReviewer, OtherReviewerRole, Now));
        Assert.Throws<AccessDeniedException>(() => draft.SubmitForReview(Reviewer, ReviewerRole, Now));
        Assert.Throws<AccessDeniedException>(() => pending.WithdrawFromReview(Reviewer, Now));
        Assert.Throws<AccessDeniedException>(() => approved.CompleteDistribution(Reviewer, LocalRecipient, Now));
        Assert.DoesNotContain(Reviewer, approved.ContributorIds);
    }

    [Fact]
    public void Withdrawal_closes_the_attempt_and_keeps_it_in_history()
    {
        var submission = InStatus(SubmissionStatus.PendingReview);
        var attempt = submission.DecisionAttempts.Single();

        submission.WithdrawFromReview(OtherEditor, Now.AddDays(3));

        Assert.Equal(SubmissionStatus.Draft, submission.Status);
        Assert.Null(submission.CurrentDecisionAttemptId);
        Assert.Equal(DecisionOutcome.Withdrawn, attempt.Outcome);
        Assert.Equal(OtherEditor, attempt.DecidedBy);
        Assert.Equal(Now.AddDays(3), attempt.DecidedAt);
        Assert.Null(attempt.ReturnReason);
        Assert.Single(submission.Snapshots);

        var entry = submission.AuditEntries.Last();
        Assert.Equal(AuditAction.WithdrawnFromReview, entry.Action);
        Assert.Equal(attempt.Id, entry.DecisionAttemptId);
        Assert.Equal(attempt.SnapshotId, entry.SnapshotId);
    }

    [Fact]
    public void Withdrawn_submission_can_go_to_another_reviewer()
    {
        var submission = InStatus(SubmissionStatus.PendingReview);
        submission.WithdrawFromReview(Editor, Now);

        submission.AssignReviewer(Editor, OtherReviewer, OtherReviewerRole, Now);
        submission.SubmitForReview(Editor, OtherReviewerRole, Now);
        submission.Approve(OtherReviewer, submission.CurrentDecisionAttemptId!.Value, Now);

        Assert.Equal([1, 2], submission.Snapshots.Select(s => s.Version));
        Assert.Equal(
            [DecisionOutcome.Withdrawn, DecisionOutcome.Approved],
            submission.DecisionAttempts.Select(a => a.Outcome));
        Assert.Contains(submission.AuditEntries, e => e.Action == AuditAction.ResubmittedForReview);
    }

    [Fact]
    public void Decisions_are_reserved_for_the_assigned_reviewer()
    {
        var submission = InStatus(SubmissionStatus.PendingReview);
        var attemptId = submission.CurrentDecisionAttemptId!.Value;

        foreach (var actor in new[] { Editor, OtherReviewer })
        {
            Assert.Throws<AccessDeniedException>(() => submission.Approve(actor, attemptId, Now));
            Assert.Throws<AccessDeniedException>(() => submission.ReturnForRevision(actor, attemptId, "No", Now));
        }

        Assert.Equal(SubmissionStatus.PendingReview, submission.Status);
    }

    private static void AssertRule(string expectedCode, Action action) =>
        Assert.Equal(expectedCode, Assert.Throws<BusinessRuleViolationException>(action).Code);
}
