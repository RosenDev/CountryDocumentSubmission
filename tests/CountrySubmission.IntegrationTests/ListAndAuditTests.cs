using System.Net;
using CountrySubmission.IntegrationTests.Infrastructure;
using CountrySubmission.Submissions.Domain;
using CountrySubmission.Submissions.Infrastructure.Data;

namespace CountrySubmission.IntegrationTests;

public sealed class ListAndAuditTests(ApiFixture fixture) : IntegrationTest(fixture)
{
    [Fact]
    public async Task List_contains_only_submissions_the_user_may_read()
    {
        var submission = await PendingReviewAsync();

        Assert.Contains(submission.Id, await AllIdsAsync(Alice));
        Assert.Contains(submission.Id, await AllIdsAsync(Elena));
        Assert.Contains(submission.Id, await AllIdsAsync(Bob));
        foreach (var user in new[] { George, Maria, John })
        {
            Assert.DoesNotContain(submission.Id, await AllIdsAsync(user));
        }
    }

    [Fact]
    public async Task List_is_paged_newest_first_and_can_be_filtered()
    {
        var firstCountry = await Fixture.CreateCountryAsync("X1");
        var secondCountry = await Fixture.CreateCountryAsync("X2");
        var reviewerId = await Fixture.CreateUserAsync((secondCountry, CountryRole.Reviewer));
        var editor = ClientFor(await Fixture.CreateUserAsync(
            (firstCountry, CountryRole.Editor),
            (secondCountry, CountryRole.Editor)));
        var ids = new List<Guid>();
        for (var i = 0; i < 5; i++)
        {
            var country = i == 0 ? firstCountry : secondCountry;
            ids.Add((await editor.CreateAsync(country).ReadSubmissionAsync()).Id);
        }

        await editor.UploadAsync(ids[4], TestDocuments.Pdf()).ReadSubmissionAsync();
        await editor.AssignAsync(ids[4], reviewerId).ReadSubmissionAsync();
        await editor.SubmitAsync(ids[4]).ReadSubmissionAsync();

        Task<PageBody<SubmissionBody>> List(string query) =>
            editor.ReadAsync<PageBody<SubmissionBody>>($"/submissions?{query}");

        var pages = new[] { await List("pageSize=2"), await List("page=2&pageSize=2"), await List("page=3&pageSize=2") };
        Assert.Equal(Enumerable.Reverse(ids), pages.SelectMany(p => p.Items).Select(s => s.Id));
        Assert.All(pages, p => Assert.Equal(5, p.TotalCount));
        Assert.Empty((await List("page=1000000&pageSize=100")).Items);

        Assert.Equal([ids[4]], (await List("status=PendingReview")).Items.Select(s => s.Id));
        Assert.Equal([ids[0]], (await List($"countryId={firstCountry}&status=Draft")).Items.Select(s => s.Id));
        Assert.Empty((await List("status=Completed")).Items);
    }

    [Theory]
    [InlineData("page=0")]
    [InlineData("page=-1")]
    [InlineData("page=2147483647")]
    [InlineData("pageSize=0")]
    [InlineData("pageSize=101")]
    [InlineData("status=Unknown")]
    [InlineData("status=99")]
    [InlineData("countryId=abc")]
    public async Task Invalid_list_parameters_are_rejected(string query) =>
        await Alice.Http.GetAsync($"/submissions?{query}").ShouldFailAsync(HttpStatusCode.BadRequest, "invalid_request");

    [Fact]
    public async Task Responses_never_embed_document_content()
    {
        var pending = await PendingReviewAsync();
        var encoded = Convert.ToBase64String(TestDocuments.Pdf("A"))[..12];

        foreach (var url in new[] { "/submissions", $"/submissions/{pending.Id}", $"/submissions/{pending.Id}/snapshots", $"/submissions/{pending.Id}/audit" })
        {
            Assert.DoesNotContain(encoded, await Alice.Http.GetStringAsync(url));
        }
    }

    [Fact]
    public async Task Rejected_actions_leave_no_audit_entry()
    {
        var pending = await PendingReviewAsync();
        var before = await Alice.AuditAsync(pending.Id);

        await George.ApproveAsync(pending.Id, pending.CurrentDecisionAttemptId)
            .ShouldFailAsync(HttpStatusCode.Forbidden, "forbidden");
        await Bob.ApproveAsync(pending.Id, Guid.NewGuid())
            .ShouldFailAsync(HttpStatusCode.Conflict, "decision_attempt_mismatch");
        await Alice.UploadAsync(pending.Id, TestDocuments.Pdf("B"))
            .ShouldFailAsync(HttpStatusCode.Conflict, "invalid_workflow_transition");

        Assert.Equal(before.Select(a => a.Id), (await Alice.AuditAsync(pending.Id)).Select(a => a.Id));
    }

    [Fact]
    public async Task Audit_trail_names_the_actor_and_is_paged_in_order()
    {
        var submission = await ReadyToSubmitAsync();
        await Alice.AssignAsync(submission.Id, DemoData.Bob).ReadSubmissionAsync();
        await Alice.AssignAsync(submission.Id, DemoData.George).ReadSubmissionAsync();

        var page = await Alice.ReadAsync<PageBody<AuditBody>>($"/submissions/{submission.Id}/audit?page=2&pageSize=3");

        Assert.Equal(4, page.TotalCount);
        var entry = Assert.Single(page.Items);
        Assert.Equal((4, "ReviewerReassigned", "Alice (BG Editor)"), (entry.Sequence, entry.Action, entry.ActorName));
        Assert.Equal(DemoData.George.ToString(), entry.Details["reviewerId"]);
        Assert.Equal(DemoData.Bob.ToString(), entry.Details["previousReviewerId"]);
    }

    [Theory]
    [InlineData("PUT")]
    [InlineData("PATCH")]
    [InlineData("DELETE")]
    public async Task History_has_no_modifying_endpoints(string method)
    {
        var completed = await CompletedAsync();
        var root = $"/submissions/{completed.Id}";

        foreach (var url in new[] { root, $"{root}/audit", $"{root}/snapshots", $"{root}/snapshots/{completed.ApprovedSnapshotId}/content", $"{root}/decision-attempts" })
        {
            using var request = new HttpRequestMessage(new HttpMethod(method), url);
            Assert.Equal(HttpStatusCode.MethodNotAllowed, (await Alice.Http.SendAsync(request)).StatusCode);
        }
    }

    private static async Task<List<Guid>> AllIdsAsync(ApiClient client)
    {
        var ids = new List<Guid>();
        for (var page = 1; ; page++)
        {
            var result = await client.ReadAsync<PageBody<SubmissionBody>>($"/submissions?page={page}&pageSize=100");
            ids.AddRange(result.Items.Select(s => s.Id));
            if (result.Items.Length < 100)
            {
                return ids;
            }
        }
    }
}
