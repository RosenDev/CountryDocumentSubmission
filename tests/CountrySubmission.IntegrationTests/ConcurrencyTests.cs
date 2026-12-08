using System.Net;
using CountrySubmission.Common.Infrastructure.Exceptions;
using CountrySubmission.IntegrationTests.Infrastructure;
using CountrySubmission.Submissions.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CountrySubmission.IntegrationTests;

public sealed class ConcurrencyTests : IntegrationTest, IDisposable
{
    private const int Rounds = 5;

    private readonly SaveBarrier _barrier = new();
    private readonly WebApplicationFactory<Program> _factory;

    public ConcurrencyTests(ApiFixture fixture)
        : base(fixture) =>
        _factory = fixture.Factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.ConfigureDbContext<SubmissionDbContext>(options => options.AddInterceptors(_barrier))));

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task Approve_and_return_at_the_same_time_yield_exactly_one_decision()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var pending = await PendingReviewAsync();

            var winner = await RaceAsync(
                () => Bob.ApproveAsync(pending.Id, pending.CurrentDecisionAttemptId),
                () => Bob.ReturnAsync(pending.Id, pending.CurrentDecisionAttemptId));

            var final = await Alice.GetAsync(pending.Id);
            var attempt = (await Alice.AttemptsAsync(pending.Id)).Single();
            var lastAction = (await Alice.AuditAsync(pending.Id)).Last().Action;
            Assert.Equal(winner == 0 ? "Approved" : "ReturnedForRevision", final.Status);
            Assert.Equal(winner == 0 ? "Approved" : "Returned", attempt.Outcome);
            Assert.Equal(winner == 0 ? "Approved" : "ReturnedForRevision", lastAction);
            Assert.Equal(winner == 0, final.ApprovedSnapshotId is not null);
            Assert.Equal(5, (await Alice.AuditAsync(pending.Id)).Length);
        }
    }

    [Fact]
    public async Task Approve_and_withdraw_at_the_same_time_yield_exactly_one_outcome()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var pending = await PendingReviewAsync();

            var winner = await RaceAsync(
                () => Bob.ApproveAsync(pending.Id, pending.CurrentDecisionAttemptId),
                () => Alice.WithdrawAsync(pending.Id));

            var final = await Alice.GetAsync(pending.Id);
            Assert.Equal(winner == 0 ? "Approved" : "Draft", final.Status);
            Assert.Equal(winner == 0, final.ApprovedSnapshotId is not null);
            Assert.Equal(winner == 0 ? "Approved" : "Withdrawn", (await Alice.AttemptsAsync(pending.Id)).Single().Outcome);
        }
    }

    [Fact]
    public async Task Editor_who_starts_working_while_being_assigned_never_becomes_the_reviewer()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var ready = await ReadyToSubmitAsync();

            var winner = await RaceAsync(
                () => Alice.AssignAsync(ready.Id, DemoData.Elena),
                () => Elena.UploadAsync(ready.Id, TestDocuments.Pdf("by Elena")));

            Assert.Equal(winner == 0 ? DemoData.Elena : DemoData.Bob, (await Alice.GetAsync(ready.Id)).AssignedReviewerId);
            Assert.Equal(
                TestDocuments.Pdf(winner == 0 ? "A" : "by Elena"),
                await Alice.Http.GetByteArrayAsync($"/submissions/{ready.Id}/document"));
        }
    }

    [Fact]
    public async Task Double_submit_creates_one_snapshot_and_one_attempt()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var draft = await ReadyToSubmitAsync();

            await RaceAsync(
                () => Alice.SubmitAsync(draft.Id),
                () => Alice.SubmitAsync(draft.Id),
                () => Alice.SubmitAsync(draft.Id));

            Assert.Equal("PendingReview", (await Alice.GetAsync(draft.Id)).Status);
            Assert.Single(await Alice.SnapshotsAsync(draft.Id));
            Assert.Single(await Alice.AttemptsAsync(draft.Id));
            Assert.Single(await Alice.AuditAsync(draft.Id), a => a.Action == "SubmittedForReview");
        }
    }

    [Fact]
    public async Task Double_distribution_records_one_recipient()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var approved = await ApprovedAsync();

            var winner = await RaceAsync(
                () => Alice.DistributeAsync(approved.Id, DemoData.SofiaArchive),
                () => Alice.DistributeAsync(approved.Id, DemoData.PlovdivOffice));

            var final = await Alice.GetAsync(approved.Id);
            Assert.Equal("Completed", final.Status);
            Assert.Equal(winner == 0 ? DemoData.SofiaArchive : DemoData.PlovdivOffice, final.Distribution!.RecipientId);
            Assert.Single(await Alice.AuditAsync(approved.Id), a => a.Action == "DistributionCompleted");
        }
    }

    [Fact]
    public async Task Upload_during_submit_never_mixes_document_versions()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var ready = await ReadyToSubmitAsync();

            var winner = await RaceAsync(
                () => Alice.SubmitAsync(ready.Id),
                () => Alice.UploadAsync(ready.Id, TestDocuments.Pdf("B")));

            var final = await Alice.GetAsync(ready.Id);
            var snapshots = await Alice.SnapshotsAsync(ready.Id);
            var draft = await Alice.Http.GetByteArrayAsync($"/submissions/{ready.Id}/document");
            if (winner == 0)
            {
                Assert.Equal("PendingReview", final.Status);
                Assert.Equal(TestDocuments.Pdf("A"), draft);
                using var download = await Alice.DownloadSnapshotAsync(ready.Id, snapshots.Single().Id);
                Assert.Equal(TestDocuments.Pdf("A"), await download.Content.ReadAsByteArrayAsync());
            }
            else
            {
                Assert.Equal("Draft", final.Status);
                Assert.Equal(TestDocuments.Pdf("B"), draft);
                Assert.Empty(snapshots);
            }
        }
    }

    [Fact]
    public async Task Reassignment_during_submit_never_sends_the_document_to_the_wrong_reviewer()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var ready = await ReadyToSubmitAsync();

            var winner = await RaceAsync(
                () => Alice.SubmitAsync(ready.Id),
                () => Alice.AssignAsync(ready.Id, DemoData.George));

            var final = await Alice.GetAsync(ready.Id);
            var attempts = await Alice.AttemptsAsync(ready.Id);
            if (winner == 0)
            {
                Assert.Equal(DemoData.Bob, final.AssignedReviewerId);
                Assert.Equal(DemoData.Bob, attempts.Single().AssignedReviewerId);
            }
            else
            {
                Assert.Equal(("Draft", DemoData.George), (final.Status, final.AssignedReviewerId));
                Assert.Empty(attempts);
            }
        }
    }

    [Fact]
    public async Task Two_first_uploads_at_the_same_time_keep_one_draft()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var id = (await Alice.CreateAsync(DemoData.Bulgaria).ReadSubmissionAsync()).Id;

            var winner = await RaceAsync(
                () => Alice.UploadAsync(id, TestDocuments.Pdf("A")),
                () => Alice.UploadAsync(id, TestDocuments.Pdf("B")));

            Assert.Equal(
                TestDocuments.Pdf(winner == 0 ? "A" : "B"),
                await Alice.Http.GetByteArrayAsync($"/submissions/{id}/document"));
            Assert.Equal(2, (await Alice.AuditAsync(id)).Length);
        }
    }

    [Fact]
    public async Task Losing_request_succeeds_when_repeated_on_the_new_state()
    {
        var ready = await ReadyToSubmitAsync();
        Func<Task<HttpResponseMessage>>[] uploads =
        [
            () => Alice.UploadAsync(ready.Id, TestDocuments.Pdf("B")),
            () => Alice.UploadAsync(ready.Id, TestDocuments.Pdf("C"))
        ];

        var winner = await RaceAsync(uploads);
        await uploads[1 - winner]().ReadSubmissionAsync();

        Assert.Equal(2, (await Alice.AuditAsync(ready.Id)).Count(a => a.Action == "DocumentReplaced"));
    }

    [Fact]
    public async Task Stale_concurrency_token_alone_is_enough_to_reject_a_write()
    {
        var ready = await ReadyToSubmitAsync();

        await Fixture.QueryDbAsync(async db =>
        {
            var stale = await db.Submissions.SingleAsync(s => s.Id == ready.Id);
            await Alice.AssignAsync(ready.Id, DemoData.George).ReadSubmissionAsync();

            db.Entry(stale).Property(s => s.UpdatedAt).CurrentValue = stale.UpdatedAt.AddDays(1);
            var exception = await Assert.ThrowsAsync<ConcurrencyConflictException>(() => db.SaveChangesAsync());
            Assert.IsType<DbUpdateConcurrencyException>(exception.InnerException);
            return true;
        });

        Assert.Equal(DemoData.George, (await Alice.GetAsync(ready.Id)).AssignedReviewerId);
    }

    protected override ApiClient ClientFor(Guid userId) => new(_factory.CreateClient(), userId);

    private async Task<int> RaceAsync(params Func<Task<HttpResponseMessage>>[] requests)
    {
        _barrier.Expect(requests.Length);

        var responses = await Task.WhenAll(requests.Select(request => Task.Run(request)));

        var winner = Assert.Single(responses, r => r.IsSuccessStatusCode);
        foreach (var loser in responses.Where(r => r != winner))
        {
            await Task.FromResult(loser).ShouldFailAsync(HttpStatusCode.Conflict, "concurrency_conflict");
        }

        return Array.IndexOf(responses, winner);
    }
}
