using System.Net;
using System.Net.Http.Json;
using System.Text;
using CountrySubmission.IntegrationTests.Infrastructure;
using CountrySubmission.Submissions.Domain;
using CountrySubmission.Submissions.Infrastructure.Data;

namespace CountrySubmission.IntegrationTests;

public sealed class WorkflowRuleTests(ApiFixture fixture) : IntegrationTest(fixture)
{
    [Fact]
    public async Task Creating_returns_201_with_the_location_of_a_draft()
    {
        var response = await Alice.CreateAsync(DemoData.Bulgaria);
        var created = await response.ReadOkAsync<SubmissionBody>();

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal($"/submissions/{created.Id}", response.Headers.Location!.AbsolutePath);
        Assert.Equal("Draft", created.Status);
        Assert.Equal(DemoData.Alice, created.EditorId);

        var read = await Alice.GetAsync(created.Id);
        Assert.Equal(created.CreatedAt, read.CreatedAt);
        Assert.Equal(created.UpdatedAt, read.UpdatedAt);
        Assert.Null(read.DraftDocument);
        Assert.Null(read.Distribution);
    }

    [Fact]
    public async Task Submitting_without_a_document_is_rejected()
    {
        var submission = await Alice.CreateAsync(DemoData.Bulgaria).ReadSubmissionAsync();
        await Alice.AssignAsync(submission.Id, DemoData.Bob).ReadSubmissionAsync();

        await Alice.SubmitAsync(submission.Id).ShouldFailAsync(HttpStatusCode.Conflict, "document_required");
        Assert.Equal("Draft", (await Alice.GetAsync(submission.Id)).Status);
    }

    [Fact]
    public async Task Submitting_without_a_reviewer_is_rejected()
    {
        var submission = await Alice.CreateAsync(DemoData.Bulgaria).ReadSubmissionAsync();
        await Alice.UploadAsync(submission.Id, TestDocuments.Pdf()).ReadSubmissionAsync();

        await Alice.SubmitAsync(submission.Id).ShouldFailAsync(HttpStatusCode.Conflict, "reviewer_required");
    }

    [Fact]
    public async Task Only_reviewers_of_the_same_country_can_be_assigned()
    {
        var submission = await Alice.CreateAsync(DemoData.Bulgaria).ReadSubmissionAsync();

        foreach (var ineligible in new[] { DemoData.John, DemoData.Maria, DemoData.Alice, Guid.NewGuid() })
        {
            await Alice.AssignAsync(submission.Id, ineligible)
                .ShouldFailAsync(HttpStatusCode.Conflict, "reviewer_not_eligible");
        }

        Assert.Null((await Alice.GetAsync(submission.Id)).AssignedReviewerId);
    }

    [Fact]
    public async Task User_with_both_roles_cannot_review_their_own_submission()
    {
        var submission = await Elena.CreateAsync(DemoData.Bulgaria).ReadSubmissionAsync();

        await Elena.AssignAsync(submission.Id, DemoData.Elena)
            .ShouldFailAsync(HttpStatusCode.Conflict, "reviewer_not_eligible");
    }

    [Fact]
    public async Task Reviewer_whose_role_was_revoked_after_assignment_blocks_submission()
    {
        var reviewer = await Fixture.CreateUserAsync((DemoData.Bulgaria, CountryRole.Reviewer));
        var submission = await ReadyToSubmitAsync();
        await Alice.AssignAsync(submission.Id, reviewer).ReadSubmissionAsync();
        await Fixture.RevokeRoleAsync(reviewer, DemoData.Bulgaria, CountryRole.Reviewer);

        await Alice.SubmitAsync(submission.Id).ShouldFailAsync(HttpStatusCode.Conflict, "reviewer_not_eligible");
    }

    [Fact]
    public async Task Approval_of_an_outdated_attempt_is_rejected()
    {
        var returned = await ReturnedAsync();
        var outdated = returned.CurrentDecisionAttemptId;
        var resubmitted = await Alice.SubmitAsync(returned.Id).ReadSubmissionAsync();

        await Bob.ApproveAsync(returned.Id, outdated)
            .ShouldFailAsync(HttpStatusCode.Conflict, "decision_attempt_mismatch");
        await Bob.ReturnAsync(returned.Id, outdated)
            .ShouldFailAsync(HttpStatusCode.Conflict, "decision_attempt_mismatch");

        var current = await Alice.GetAsync(returned.Id);
        Assert.Equal("PendingReview", current.Status);
        Assert.Equal(resubmitted.CurrentDecisionAttemptId, current.CurrentDecisionAttemptId);
    }

    [Fact]
    public async Task Attempt_of_another_submission_cannot_be_used()
    {
        var target = await PendingReviewAsync();
        var other = await PendingReviewAsync();

        await Bob.ApproveAsync(target.Id, other.CurrentDecisionAttemptId)
            .ShouldFailAsync(HttpStatusCode.Conflict, "decision_attempt_mismatch");
        Assert.Equal("PendingReview", (await Alice.GetAsync(other.Id)).Status);
    }

    [Theory]
    [InlineData("Draft")]
    [InlineData("PendingReview")]
    [InlineData("ReturnedForRevision")]
    [InlineData("Completed")]
    public async Task Distribution_is_possible_only_after_approval_and_only_once(string status)
    {
        var submission = await InStatusAsync(status);

        await Alice.DistributeAsync(submission.Id, DemoData.PlovdivOffice)
            .ShouldFailAsync(HttpStatusCode.Conflict, "invalid_workflow_transition");
        Assert.Equal(status, (await Alice.GetAsync(submission.Id)).Status);
    }

    [Fact]
    public async Task Recipient_must_exist_in_the_submission_country()
    {
        var submission = await ApprovedAsync();

        await Alice.DistributeAsync(submission.Id, Guid.NewGuid())
            .ShouldFailAsync(HttpStatusCode.Conflict, "recipient_not_eligible");
        await Alice.DistributeAsync(submission.Id, DemoData.BerlinArchive)
            .ShouldFailAsync(HttpStatusCode.Conflict, "recipient_not_eligible");
        Assert.Equal("Approved", (await Alice.GetAsync(submission.Id)).Status);
    }

    [Theory]
    [InlineData("PendingReview")]
    [InlineData("Approved")]
    [InlineData("Completed")]
    public async Task Locked_submission_accepts_no_editor_changes(string status)
    {
        var submission = await InStatusAsync(status);

        await Alice.UploadAsync(submission.Id, TestDocuments.Pdf("B"))
            .ShouldFailAsync(HttpStatusCode.Conflict, "invalid_workflow_transition");
        await Alice.AssignAsync(submission.Id, DemoData.George)
            .ShouldFailAsync(HttpStatusCode.Conflict, "invalid_workflow_transition");
        await Alice.SubmitAsync(submission.Id)
            .ShouldFailAsync(HttpStatusCode.Conflict, "invalid_workflow_transition");

        var draft = await Alice.Http.GetByteArrayAsync($"/submissions/{submission.Id}/document");
        Assert.Equal(TestDocuments.Pdf("A"), draft);
        Assert.Single(await Alice.SnapshotsAsync(submission.Id));
    }

    [Theory]
    [InlineData("Draft")]
    [InlineData("ReturnedForRevision")]
    [InlineData("Approved")]
    [InlineData("Completed")]
    public async Task Decisions_are_possible_only_while_pending(string status)
    {
        var submission = await InStatusAsync(status);
        var attemptId = submission.CurrentDecisionAttemptId ?? Guid.NewGuid();

        await Bob.ApproveAsync(submission.Id, attemptId)
            .ShouldFailAsync(HttpStatusCode.Conflict, "invalid_workflow_transition");
        await Bob.ReturnAsync(submission.Id, attemptId)
            .ShouldFailAsync(HttpStatusCode.Conflict, "invalid_workflow_transition");
    }

    [Fact]
    public async Task Return_without_a_valid_reason_is_rejected()
    {
        var pending = await PendingReviewAsync();

        async Task Reject(string? reason, string code) =>
            await Bob.ReturnAsync(pending.Id, pending.CurrentDecisionAttemptId, reason)
                .ShouldFailAsync(HttpStatusCode.BadRequest, code);

        await Reject(null, "invalid_request");
        await Reject("", "invalid_request");
        await Reject("   ", "invalid_request");
        await Reject("a\0b", "return_reason_invalid");
        await Reject(new string('x', 2001), "return_reason_invalid");
        Assert.Equal("PendingReview", (await Alice.GetAsync(pending.Id)).Status);
    }

    [Fact]
    public async Task Return_reason_keeps_unicode_and_line_breaks()
    {
        const string reason = "Липсва приложение №2.\nMoney: €5 \U0001F4C4 'quotes' \"double\" <b>";
        var pending = await PendingReviewAsync();

        await Bob.ReturnAsync(pending.Id, pending.CurrentDecisionAttemptId, reason).ReadSubmissionAsync();

        Assert.Equal(reason, (await Alice.AttemptsAsync(pending.Id)).Single().ReturnReason);
        Assert.Equal(reason, (await Alice.AuditAsync(pending.Id)).Last().Details["reason"]);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("null")]
    [InlineData("")]
    [InlineData("{ not json")]
    [InlineData("""{"decisionAttemptId": null}""")]
    [InlineData("""{"decisionAttemptId": "not-a-guid"}""")]
    [InlineData("""{"decisionAttemptId": "00000000-0000-0000-0000-000000000000", "reason": "\ud800"}""")]
    public async Task Malformed_request_bodies_are_rejected_without_internal_details(string json)
    {
        var pending = await PendingReviewAsync();

        var response = Bob.Http.PostAsync(
            $"/submissions/{pending.Id}/return",
            new StringContent(json, Encoding.UTF8, "application/json"));

        await response.ShouldFailAsync(HttpStatusCode.BadRequest, "invalid_request");
        Assert.DoesNotContain("CountrySubmission.", await (await response).Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData("utf-16")]
    [InlineData("utf-32")]
    [InlineData("unknown")]
    public async Task Json_in_another_encoding_than_utf8_is_rejected(string charset)
    {
        var pending = await PendingReviewAsync();
        var content = new ByteArrayContent("{"u8.ToArray());
        content.Headers.TryAddWithoutValidation("Content-Type", $"application/json; charset={charset}");

        await Bob.Http.PostAsync($"/submissions/{pending.Id}/return", content)
            .ShouldFailAsync(HttpStatusCode.UnsupportedMediaType, "unsupported_media_type");
    }

    [Fact]
    public async Task Client_cannot_choose_the_approved_snapshot()
    {
        var returned = await ReturnedAsync();
        var oldSnapshot = (await Alice.SnapshotsAsync(returned.Id)).Single();
        var pending = await Alice.SubmitAsync(returned.Id).ReadSubmissionAsync();

        await (await Bob.Http.PostAsJsonAsync($"/submissions/{pending.Id}/approve", new
        {
            decisionAttemptId = pending.CurrentDecisionAttemptId,
            snapshotId = oldSnapshot.Id,
            approvedSnapshotId = oldSnapshot.Id,
            status = "Completed"
        })).ReadOkAsync<SubmissionBody>();

        var approved = await Alice.GetAsync(pending.Id);
        Assert.Equal("Approved", approved.Status);
        Assert.Equal((await Alice.SnapshotsAsync(pending.Id))[1].Id, approved.ApprovedSnapshotId);
    }

    [Fact]
    public async Task Withdrawn_submission_goes_to_another_reviewer_and_keeps_its_history()
    {
        var pending = await PendingReviewAsync();

        var withdrawn = await Alice.WithdrawAsync(pending.Id).ReadSubmissionAsync();
        Assert.Equal("Draft", withdrawn.Status);
        Assert.Null(withdrawn.CurrentDecisionAttemptId);
        await Bob.ApproveAsync(pending.Id, pending.CurrentDecisionAttemptId)
            .ShouldFailAsync(HttpStatusCode.Conflict, "invalid_workflow_transition");

        await Alice.AssignAsync(pending.Id, DemoData.George).ReadSubmissionAsync();
        var resubmitted = await Alice.SubmitAsync(pending.Id).ReadSubmissionAsync();
        await George.ApproveAsync(pending.Id, resubmitted.CurrentDecisionAttemptId).ReadSubmissionAsync();

        var attempts = await Alice.AttemptsAsync(pending.Id);
        Assert.Equal(["Withdrawn", "Approved"], attempts.Select(a => a.Outcome));
        Assert.Equal([DemoData.Bob, DemoData.George], attempts.Select(a => a.AssignedReviewerId));
        Assert.Equal([DemoData.Alice, DemoData.George], attempts.Select(a => a.DecidedBy!.Value));
        Assert.Equal([false, true], (await Alice.SnapshotsAsync(pending.Id)).Select(s => s.IsApproved));
        Assert.Contains(await Alice.AuditAsync(pending.Id), a => a.Action == "WithdrawnFromReview" && a.ActorId == DemoData.Alice);
    }

    [Fact]
    public async Task Submission_is_not_stuck_when_the_reviewer_loses_the_role()
    {
        var reviewerId = await Fixture.CreateUserAsync((DemoData.Bulgaria, CountryRole.Reviewer));
        var submission = await ReadyToSubmitAsync();
        await Alice.AssignAsync(submission.Id, reviewerId).ReadSubmissionAsync();
        await Alice.SubmitAsync(submission.Id).ReadSubmissionAsync();
        await Fixture.RevokeRoleAsync(reviewerId, DemoData.Bulgaria, CountryRole.Reviewer);

        await Alice.WithdrawAsync(submission.Id).ReadSubmissionAsync();
        await Alice.AssignAsync(submission.Id, DemoData.Bob).ReadSubmissionAsync();

        Assert.Equal("PendingReview", (await Alice.SubmitAsync(submission.Id).ReadSubmissionAsync()).Status);
    }

    [Theory]
    [InlineData("Draft")]
    [InlineData("ReturnedForRevision")]
    [InlineData("Approved")]
    [InlineData("Completed")]
    public async Task Only_a_submission_in_review_can_be_withdrawn(string status)
    {
        var submission = await InStatusAsync(status);

        await Alice.WithdrawAsync(submission.Id)
            .ShouldFailAsync(HttpStatusCode.Conflict, "invalid_workflow_transition");
        Assert.Equal(status, (await Alice.GetAsync(submission.Id)).Status);
    }

    [Fact]
    public async Task Returned_submission_can_go_to_a_different_reviewer()
    {
        var returned = await ReturnedAsync();
        await Alice.AssignAsync(returned.Id, DemoData.George).ReadSubmissionAsync();
        var pending = await Alice.SubmitAsync(returned.Id).ReadSubmissionAsync();

        await Bob.ApproveAsync(pending.Id, pending.CurrentDecisionAttemptId)
            .ShouldFailAsync(HttpStatusCode.Forbidden, "forbidden");
        await George.ApproveAsync(pending.Id, pending.CurrentDecisionAttemptId).ReadSubmissionAsync();

        Assert.Equal(
            [DemoData.Bob, DemoData.George],
            (await Alice.AttemptsAsync(pending.Id)).Select(a => a.AssignedReviewerId));
    }

    [Theory]
    [InlineData("Draft", new[] { "UploadDocument", "AssignReviewer", "SubmitForReview" }, new string[0])]
    [InlineData("PendingReview", new[] { "WithdrawFromReview" }, new[] { "Approve", "ReturnForRevision" })]
    [InlineData("ReturnedForRevision", new[] { "UploadDocument", "AssignReviewer", "SubmitForReview" }, new string[0])]
    [InlineData("Approved", new[] { "CompleteDistribution" }, new string[0])]
    [InlineData("Completed", new string[0], new string[0])]
    public async Task Available_actions_depend_on_status_and_user(string status, string[] forEditor, string[] forReviewer)
    {
        var submission = await InStatusAsync(status);

        Assert.Equal(forEditor, (await Alice.GetAsync(submission.Id)).AvailableActions);
        Assert.Equal(forReviewer, (await Bob.GetAsync(submission.Id)).AvailableActions);
    }

    [Fact]
    public async Task Submit_is_not_offered_until_document_and_reviewer_are_set()
    {
        var submission = await Alice.CreateAsync(DemoData.Bulgaria).ReadSubmissionAsync();

        Assert.Equal(["UploadDocument", "AssignReviewer"], (await Alice.GetAsync(submission.Id)).AvailableActions!);
    }
}
