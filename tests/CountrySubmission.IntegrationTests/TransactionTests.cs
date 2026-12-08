using System.Net;
using CountrySubmission.IntegrationTests.Infrastructure;
using CountrySubmission.Submissions.Infrastructure.Data;

namespace CountrySubmission.IntegrationTests;

/// <summary>Makes PostgreSQL itself fail one of the writes, then checks that none of the others survived.</summary>
[Collection(ExclusiveDatabaseCollection.Name)]
public sealed class TransactionTests(ApiFixture fixture) : IntegrationTest(fixture)
{
    [Theory]
    [InlineData("AuditEntries")]
    [InlineData("DocumentSnapshots")]
    [InlineData("DecisionAttempts")]
    public async Task Failed_write_rolls_back_the_whole_submit(string failingTable)
    {
        var ready = await ReadyToSubmitAsync();

        await WithFailingInsertsAsync(failingTable, ready.Id, async () =>
        {
            var problem = await Alice.SubmitAsync(ready.Id)
                .ShouldFailAsync(HttpStatusCode.InternalServerError, "internal_error");
            Assert.Equal("An unexpected error occurred.", problem.Detail);
        });

        await AssertUnchangedAsync(ready, snapshots: 0, auditEntries: 3);

        // The submission is not damaged: the same action works once the fault is gone.
        Assert.Equal("PendingReview", (await Alice.SubmitAsync(ready.Id).ReadSubmissionAsync()).Status);
        Assert.Equal(1, (await Alice.SnapshotsAsync(ready.Id)).Single().Version);
    }

    [Fact]
    public async Task Failed_audit_entry_rolls_back_every_other_action()
    {
        var draft = await ReadyToSubmitAsync();
        await WithFailingInsertsAsync("AuditEntries", draft.Id, async () =>
        {
            await ShouldCrashAsync(Alice.UploadAsync(draft.Id, TestDocuments.Pdf("B")));
            await ShouldCrashAsync(Alice.AssignAsync(draft.Id, DemoData.George));
        });
        await AssertUnchangedAsync(draft, snapshots: 0, auditEntries: 3);
        Assert.Equal(TestDocuments.Pdf("A"), await Alice.Http.GetByteArrayAsync($"/submissions/{draft.Id}/document"));

        var pending = await PendingReviewAsync();
        await WithFailingInsertsAsync("AuditEntries", pending.Id, async () =>
        {
            await ShouldCrashAsync(Bob.ApproveAsync(pending.Id, pending.CurrentDecisionAttemptId));
            await ShouldCrashAsync(Bob.ReturnAsync(pending.Id, pending.CurrentDecisionAttemptId));
        });
        await AssertUnchangedAsync(pending, snapshots: 1, auditEntries: 4);
        Assert.Equal("Pending", (await Alice.AttemptsAsync(pending.Id)).Single().Outcome);

        var approved = await ApprovedAsync();
        await WithFailingInsertsAsync("AuditEntries", approved.Id, () =>
            ShouldCrashAsync(Alice.DistributeAsync(approved.Id, DemoData.SofiaArchive)));
        await AssertUnchangedAsync(approved, snapshots: 1, auditEntries: 5);
    }

    [Theory]
    [InlineData("deadlock_detected")]
    [InlineData("serialization_failure")]
    [InlineData("unique_violation")]
    public async Task Conflicts_detected_by_the_database_are_reported_as_409(string condition)
    {
        var ready = await ReadyToSubmitAsync();

        await WithFailingInsertsAsync(
            "AuditEntries",
            ready.Id,
            () => Alice.SubmitAsync(ready.Id).ShouldFailAsync(HttpStatusCode.Conflict, "concurrency_conflict"),
            condition);

        await AssertUnchangedAsync(ready, snapshots: 0, auditEntries: 3);
    }

    private static Task ShouldCrashAsync(Task<HttpResponseMessage> request) =>
        request.ShouldFailAsync(HttpStatusCode.InternalServerError, "internal_error");

    private async Task AssertUnchangedAsync(SubmissionBody before, int snapshots, int auditEntries)
    {
        var after = await Alice.GetAsync(before.Id);
        Assert.Equal(before, after with { DraftDocument = null, Distribution = null, AvailableActions = null });
        Assert.Null(after.Distribution);
        Assert.Equal(snapshots, (await Alice.SnapshotsAsync(before.Id)).Length);
        Assert.Equal(snapshots, (await Alice.AttemptsAsync(before.Id)).Length);
        Assert.Equal(auditEntries, (await Alice.AuditAsync(before.Id)).Length);
    }

    private async Task WithFailingInsertsAsync(
        string table,
        Guid submissionId,
        Func<Task> action,
        string condition = "raise_exception")
    {
        var name = $"test_fault_{Guid.NewGuid():N}";
        await Fixture.ExecuteSqlAsync($"""
            CREATE FUNCTION {name}() RETURNS trigger LANGUAGE plpgsql AS
            $$ BEGIN RAISE EXCEPTION 'injected fault' USING ERRCODE = '{condition}'; END; $$;
            CREATE TRIGGER {name} BEFORE INSERT ON "{table}"
            FOR EACH ROW WHEN (NEW."SubmissionId" = '{submissionId}') EXECUTE FUNCTION {name}();
            """);
        try
        {
            await action();
        }
        finally
        {
            await Fixture.ExecuteSqlAsync($"DROP FUNCTION {name}() CASCADE");
        }
    }
}
