using CountrySubmission.IntegrationTests.Infrastructure;
using CountrySubmission.Submissions.Infrastructure.Data;

namespace CountrySubmission.IntegrationTests;

public sealed class EndToEndWorkflowTests(ApiFixture fixture) : IntegrationTest(fixture)
{
    [Fact]
    public async Task Document_is_returned_revised_approved_and_distributed_with_its_full_history()
    {
        var versionA = TestDocuments.Pdf("version A");
        var versionB = TestDocuments.Docx();

        // Country Decision, first attempt
        var id = (await Alice.CreateAsync(DemoData.Bulgaria).ReadSubmissionAsync()).Id;
        await Alice.UploadAsync(id, versionA, "decision.pdf").ReadSubmissionAsync();

        var reviewers = await Alice.ReadAsync<NamedBody[]>($"/countries/{DemoData.Bulgaria}/reviewers");
        Assert.Contains(reviewers, r => r.Id == DemoData.Bob);
        await Alice.AssignAsync(id, DemoData.Bob).ReadSubmissionAsync();

        var first = await Alice.SubmitAsync(id).ReadSubmissionAsync();
        Assert.Equal("PendingReview", first.Status);
        Assert.Equal("CountryDecision", first.CurrentStep);

        var returned = await Bob.ReturnAsync(id, first.CurrentDecisionAttemptId, "Missing information").ReadSubmissionAsync();
        Assert.Equal("ReturnedForRevision", returned.Status);

        // Country Decision, second attempt
        await Alice.UploadAsync(id, versionB, "decision-v2.docx", TestDocuments.DocxType).ReadSubmissionAsync();
        var second = await Alice.SubmitAsync(id).ReadSubmissionAsync();
        Assert.NotEqual(first.CurrentDecisionAttemptId, second.CurrentDecisionAttemptId);

        var approved = await Bob.ApproveAsync(id, second.CurrentDecisionAttemptId).ReadSubmissionAsync();
        Assert.Equal("Approved", approved.Status);
        Assert.Equal("CountryDistribution", approved.CurrentStep);

        // Country Distribution
        var recipients = await Alice.ReadAsync<NamedBody[]>($"/countries/{DemoData.Bulgaria}/recipients");
        Assert.Contains(recipients, r => r.Id == DemoData.SofiaArchive);
        await Alice.DistributeAsync(id, DemoData.SofiaArchive).ReadSubmissionAsync();

        // Final state
        var final = await Alice.GetAsync(id);
        Assert.Equal("Completed", final.Status);
        Assert.Null(final.CurrentStep);
        Assert.Empty(final.AvailableActions!);

        // Both submitted versions are still there, byte for byte
        var snapshots = await Alice.SnapshotsAsync(id);
        Assert.Equal([1, 2], snapshots.Select(s => s.Version));
        Assert.Equal(["decision.pdf", "decision-v2.docx"], snapshots.Select(s => s.FileName));
        Assert.Equal([false, true], snapshots.Select(s => s.IsApproved));
        Assert.Equal(versionA, await (await Alice.DownloadSnapshotAsync(id, snapshots[0].Id)).Content.ReadAsByteArrayAsync());
        Assert.Equal(versionB, await (await Bob.DownloadSnapshotAsync(id, snapshots[1].Id)).Content.ReadAsByteArrayAsync());

        // The approval and the distribution point at the second version
        Assert.Equal(snapshots[1].Id, final.ApprovedSnapshotId);
        Assert.Equal(snapshots[1].Id, final.Distribution!.ApprovedSnapshotId);
        Assert.Equal(DemoData.SofiaArchive, final.Distribution.RecipientId);
        Assert.Equal("Fictional Sofia Archive", final.Distribution.RecipientName);
        Assert.Equal(DemoData.Alice, final.Distribution.CompletedBy);

        // Both review rounds are kept
        var attempts = await Alice.AttemptsAsync(id);
        Assert.Equal(["Returned", "Approved"], attempts.Select(a => a.Outcome));
        Assert.Equal(snapshots.Select(s => s.Id), attempts.Select(a => a.SnapshotId));
        Assert.Equal("Missing information", attempts[0].ReturnReason);
        Assert.Null(attempts[1].ReturnReason);

        // Complete, ordered audit trail
        var audit = await Alice.AuditAsync(id);
        Assert.Equal(Enumerable.Range(1, 9), audit.Select(a => a.Sequence));
        Assert.Equal(
            [
                (DemoData.Alice, "SubmissionCreated", null, "Draft"),
                (DemoData.Alice, "DocumentUploaded", "Draft", "Draft"),
                (DemoData.Alice, "ReviewerAssigned", "Draft", "Draft"),
                (DemoData.Alice, "SubmittedForReview", "Draft", "PendingReview"),
                (DemoData.Bob, "ReturnedForRevision", "PendingReview", "ReturnedForRevision"),
                (DemoData.Alice, "DocumentReplaced", "ReturnedForRevision", "ReturnedForRevision"),
                (DemoData.Alice, "ResubmittedForReview", "ReturnedForRevision", "PendingReview"),
                (DemoData.Bob, "Approved", "PendingReview", "Approved"),
                (DemoData.Alice, "DistributionCompleted", "Approved", "Completed")
            ],
            audit.Select(a => (a.ActorId, a.Action, a.PreviousStatus, a.NewStatus)));

        Assert.Equal("Missing information", audit[4].Details["reason"]);
        Assert.Equal(snapshots[0].Id, audit[4].SnapshotId);
        Assert.Equal(attempts[1].Id, audit[7].DecisionAttemptId);
        Assert.Equal(snapshots[1].Id, audit[8].SnapshotId);
        Assert.Equal(DemoData.SofiaArchive.ToString(), audit[8].Details["recipientId"]);
        Assert.All(audit, a => Assert.Equal(TimeSpan.Zero, a.OccurredAt.Offset));
        Assert.Equal(audit.Select(a => a.OccurredAt).Order(), audit.Select(a => a.OccurredAt));
    }
}
