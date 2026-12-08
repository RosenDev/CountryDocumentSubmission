using System.Net;
using System.Net.Http.Json;
using CountrySubmission.IntegrationTests.Infrastructure;
using CountrySubmission.Submissions.Domain;
using CountrySubmission.Submissions.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace CountrySubmission.IntegrationTests;

public sealed class AuthorizationTests(ApiFixture fixture) : IntegrationTest(fixture)
{
    public static TheoryData<string> ReadUrls() =>
        ["", "/document", "/snapshots", "/snapshots/{snapshot}/content", "/decision-attempts", "/audit"];

    [Fact]
    public async Task Every_endpoint_except_health_requires_authentication()
    {
        var endpoints = Fixture.Factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .ToList();
        Assert.Equal(
            ["/health"],
            endpoints.Where(e => e.Metadata.GetMetadata<IAllowAnonymous>() is not null).Select(e => e.RoutePattern.RawText));

        var protectedEndpoints = endpoints.Where(e => e.Metadata.GetMetadata<IAllowAnonymous>() is null).ToList();
        Assert.Equal(17, protectedEndpoints.Count);

        var anonymous = Fixture.Factory.CreateClient();
        foreach (var endpoint in protectedEndpoints)
        {
            var url = endpoint.RoutePattern.RawText!
                .Replace("{id:guid}", Guid.NewGuid().ToString())
                .Replace("{snapshotId:guid}", Guid.NewGuid().ToString());
            var method = endpoint.Metadata.GetRequiredMetadata<HttpMethodMetadata>().HttpMethods.Single();
            using var request = new HttpRequestMessage(new HttpMethod(method), url);
            if (url.EndsWith("/document", StringComparison.Ordinal) && method == "PUT")
            {
                request.Content = new MultipartFormDataContent { { new ByteArrayContent(TestDocuments.Pdf()), "file", "a.pdf" } };
            }

            await anonymous.SendAsync(request).ShouldFailAsync(HttpStatusCode.Unauthorized, "unauthenticated");
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-guid")]
    [InlineData("99999999-9999-9999-9999-999999999999")]
    [InlineData("20000000-0000-0000-0000-000000000001, 20000000-0000-0000-0000-000000000002")]
    public async Task Invalid_or_unknown_identity_is_unauthenticated(string headerValue)
    {
        var client = Fixture.Factory.CreateClient();
        client.DefaultRequestHeaders.TryAddWithoutValidation("X-User-Id", headerValue);

        await client.GetAsync("/submissions").ShouldFailAsync(HttpStatusCode.Unauthorized, "unauthenticated");
    }

    [Fact]
    public async Task Only_editors_of_the_country_can_create_submissions()
    {
        await Bob.CreateAsync(DemoData.Bulgaria).ShouldFailAsync(HttpStatusCode.Forbidden, "forbidden");
        await Maria.CreateAsync(DemoData.Bulgaria).ShouldFailAsync(HttpStatusCode.Forbidden, "forbidden");
        await Alice.CreateAsync(Guid.NewGuid()).ShouldFailAsync(HttpStatusCode.Forbidden, "forbidden");

        await Elena.CreateAsync(DemoData.Bulgaria).ReadSubmissionAsync();
        await Elena.CreateAsync(DemoData.Germany).ShouldFailAsync(HttpStatusCode.Forbidden, "forbidden");
    }

    [Fact]
    public async Task Roles_and_countries_sent_by_the_client_are_ignored()
    {
        var bob = ClientFor(DemoData.Bob);
        bob.Http.DefaultRequestHeaders.Add("X-User-Role", "Editor");
        bob.Http.DefaultRequestHeaders.Add("X-User-Country", DemoData.Bulgaria.ToString());

        await bob.Http.PostAsJsonAsync(
                "/submissions",
                new { countryId = DemoData.Bulgaria, role = "Editor", editorId = DemoData.Alice })
            .ShouldFailAsync(HttpStatusCode.Forbidden, "forbidden");
    }

    [Fact]
    public async Task Only_the_assigned_reviewer_can_decide()
    {
        var pending = await PendingReviewAsync();

        foreach (var user in new[] { George, John, Elena, Alice, Maria })
        {
            await user.ApproveAsync(pending.Id, pending.CurrentDecisionAttemptId)
                .ShouldFailAsync(HttpStatusCode.Forbidden, "forbidden");
            await user.ReturnAsync(pending.Id, pending.CurrentDecisionAttemptId)
                .ShouldFailAsync(HttpStatusCode.Forbidden, "forbidden");
        }

        Assert.Equal("PendingReview", (await Alice.GetAsync(pending.Id)).Status);
        Assert.Equal("Approved", (await Bob.ApproveAsync(pending.Id, pending.CurrentDecisionAttemptId).ReadSubmissionAsync()).Status);
    }

    [Fact]
    public async Task Only_editors_of_the_country_can_change_submit_withdraw_or_distribute()
    {
        var draft = await ReadyToSubmitAsync();
        var pending = await PendingReviewAsync();
        var approved = await ApprovedAsync();

        foreach (var user in new[] { Bob, George, Maria, John })
        {
            await user.UploadAsync(draft.Id, TestDocuments.Pdf("X")).ShouldFailAsync(HttpStatusCode.Forbidden, "forbidden");
            await user.AssignAsync(draft.Id, DemoData.George).ShouldFailAsync(HttpStatusCode.Forbidden, "forbidden");
            await user.SubmitAsync(draft.Id).ShouldFailAsync(HttpStatusCode.Forbidden, "forbidden");
            await user.WithdrawAsync(pending.Id).ShouldFailAsync(HttpStatusCode.Forbidden, "forbidden");
            await user.DistributeAsync(approved.Id, DemoData.SofiaArchive)
                .ShouldFailAsync(HttpStatusCode.Forbidden, "forbidden");
        }

        Assert.Equal("Draft", (await Alice.GetAsync(draft.Id)).Status);
        Assert.Equal("PendingReview", (await Alice.GetAsync(pending.Id)).Status);
        Assert.Equal("Approved", (await Alice.GetAsync(approved.Id)).Status);
    }

    [Fact]
    public async Task Another_editor_of_the_country_can_finish_the_work()
    {
        var id = (await Alice.CreateAsync(DemoData.Bulgaria).ReadSubmissionAsync()).Id;

        await Elena.UploadAsync(id, TestDocuments.Pdf("by Elena")).ReadSubmissionAsync();
        await Elena.AssignAsync(id, DemoData.Bob).ReadSubmissionAsync();
        var pending = await Elena.SubmitAsync(id).ReadSubmissionAsync();
        await Bob.ApproveAsync(id, pending.CurrentDecisionAttemptId).ReadSubmissionAsync();
        await Elena.DistributeAsync(id, DemoData.SofiaArchive).ReadSubmissionAsync();

        var final = await Alice.GetAsync(id);
        Assert.Equal("Completed", final.Status);
        Assert.Equal(DemoData.Alice, final.EditorId);
        Assert.Equal(DemoData.Elena, final.Distribution!.CompletedBy);
        Assert.Equal(
            [DemoData.Alice, DemoData.Elena, DemoData.Elena, DemoData.Elena, DemoData.Bob, DemoData.Elena],
            (await Alice.AuditAsync(id)).Select(a => a.ActorId));
    }

    [Fact]
    public async Task Editor_who_worked_on_a_submission_cannot_review_it()
    {
        var submission = await ReadyToSubmitAsync();
        await Elena.UploadAsync(submission.Id, TestDocuments.Pdf("by Elena")).ReadSubmissionAsync();

        await Alice.AssignAsync(submission.Id, DemoData.Elena)
            .ShouldFailAsync(HttpStatusCode.Conflict, "reviewer_not_eligible");
        Assert.Equal(DemoData.Bob, (await Alice.GetAsync(submission.Id)).AssignedReviewerId);
    }

    [Fact]
    public async Task Editor_cannot_take_over_the_review_of_a_colleagues_submission()
    {
        var submission = await ReadyToSubmitAsync();

        await Elena.AssignAsync(submission.Id, DemoData.Elena)
            .ShouldFailAsync(HttpStatusCode.Conflict, "reviewer_not_eligible");
    }

    [Fact]
    public async Task Assigned_reviewer_with_the_editor_role_acts_only_as_reviewer()
    {
        var submission = await ReadyToSubmitAsync();
        await Alice.AssignAsync(submission.Id, DemoData.Elena).ReadSubmissionAsync();

        await Elena.UploadAsync(submission.Id, TestDocuments.Pdf("X")).ShouldFailAsync(HttpStatusCode.Forbidden, "forbidden");
        await Elena.SubmitAsync(submission.Id).ShouldFailAsync(HttpStatusCode.Forbidden, "forbidden");
        await Elena.Http.GetAsync($"/submissions/{submission.Id}/document")
            .ShouldFailAsync(HttpStatusCode.Forbidden, "forbidden");

        var pending = await Alice.SubmitAsync(submission.Id).ReadSubmissionAsync();
        var approved = await Elena.ApproveAsync(submission.Id, pending.CurrentDecisionAttemptId).ReadSubmissionAsync();
        Assert.Equal("Approved", approved.Status);
    }

    [Theory]
    [MemberData(nameof(ReadUrls))]
    public async Task Submission_is_visible_to_the_country_editors_and_the_assigned_reviewer_only(string path)
    {
        var completed = await CompletedAsync();
        var url = $"/submissions/{completed.Id}{path.Replace("{snapshot}", completed.ApprovedSnapshotId.ToString())}";
        Assert.Equal(HttpStatusCode.OK, (await Alice.Http.GetAsync(url)).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await Elena.Http.GetAsync(url)).StatusCode);

        foreach (var user in new[] { George, Maria, John })
        {
            await user.Http.GetAsync(url).ShouldFailAsync(HttpStatusCode.NotFound, "not_found");
        }
    }

    [Fact]
    public async Task Assigned_reviewer_reads_history_but_not_the_working_draft()
    {
        var returned = await ReturnedAsync();
        await Alice.UploadAsync(returned.Id, TestDocuments.Pdf("unfinished")).ReadSubmissionAsync();

        Assert.Single(await Bob.SnapshotsAsync(returned.Id));
        Assert.Single(await Bob.AttemptsAsync(returned.Id));
        Assert.NotEmpty(await Bob.AuditAsync(returned.Id));
        Assert.Null((await Bob.GetAsync(returned.Id)).DraftDocument);
        await Bob.Http.GetAsync($"/submissions/{returned.Id}/document")
            .ShouldFailAsync(HttpStatusCode.Forbidden, "forbidden");
    }

    [Fact]
    public async Task Access_follows_the_current_reviewer_assignment()
    {
        var returned = await ReturnedAsync();

        await Alice.AssignAsync(returned.Id, DemoData.George).ReadSubmissionAsync();

        await Bob.Http.GetAsync($"/submissions/{returned.Id}").ShouldFailAsync(HttpStatusCode.NotFound, "not_found");
        Assert.Single(await George.SnapshotsAsync(returned.Id));
    }

    [Fact]
    public async Task Revoking_the_reviewer_role_takes_effect_immediately()
    {
        var reviewerId = await Fixture.CreateUserAsync((DemoData.Bulgaria, CountryRole.Reviewer));
        var reviewer = ClientFor(reviewerId);
        var submission = await ReadyToSubmitAsync();
        await Alice.AssignAsync(submission.Id, reviewerId).ReadSubmissionAsync();
        var pending = await Alice.SubmitAsync(submission.Id).ReadSubmissionAsync();
        Assert.Equal(submission.Id, (await reviewer.GetAsync(submission.Id)).Id);

        await Fixture.RevokeRoleAsync(reviewerId, DemoData.Bulgaria, CountryRole.Reviewer);

        await reviewer.ApproveAsync(submission.Id, pending.CurrentDecisionAttemptId)
            .ShouldFailAsync(HttpStatusCode.Forbidden, "forbidden");
        await reviewer.Http.GetAsync($"/submissions/{submission.Id}").ShouldFailAsync(HttpStatusCode.NotFound, "not_found");
        Assert.Empty((await reviewer.ReadAsync<PageBody<SubmissionBody>>("/submissions")).Items);
    }

    [Fact]
    public async Task Revoking_the_editor_role_takes_effect_immediately()
    {
        var editorId = await Fixture.CreateUserAsync((DemoData.Bulgaria, CountryRole.Editor));
        var editor = ClientFor(editorId);
        var submission = await editor.CreateAsync(DemoData.Bulgaria).ReadSubmissionAsync();

        await Fixture.RevokeRoleAsync(editorId, DemoData.Bulgaria, CountryRole.Editor);

        await editor.UploadAsync(submission.Id, TestDocuments.Pdf()).ShouldFailAsync(HttpStatusCode.Forbidden, "forbidden");
        await editor.Http.GetAsync($"/submissions/{submission.Id}").ShouldFailAsync(HttpStatusCode.NotFound, "not_found");
        Assert.Empty((await editor.ReadAsync<PageBody<SubmissionBody>>("/submissions")).Items);
    }

    [Fact]
    public async Task Role_in_another_country_does_not_help()
    {
        var editorId = await Fixture.CreateUserAsync(
            (DemoData.Bulgaria, CountryRole.Editor),
            (DemoData.Germany, CountryRole.Editor));
        var editor = ClientFor(editorId);
        var submission = await editor.CreateAsync(DemoData.Bulgaria).ReadSubmissionAsync();
        await Fixture.RevokeRoleAsync(editorId, DemoData.Bulgaria, CountryRole.Editor);

        await editor.AssignAsync(submission.Id, DemoData.Bob).ShouldFailAsync(HttpStatusCode.Forbidden, "forbidden");
        await editor.CreateAsync(DemoData.Germany).ReadSubmissionAsync();
    }

    [Fact]
    public async Task User_can_hold_different_roles_in_different_countries()
    {
        var german = await Maria.CreateAsync(DemoData.Germany).ReadSubmissionAsync();
        await Maria.UploadAsync(german.Id, TestDocuments.Pdf()).ReadSubmissionAsync();
        await Maria.AssignAsync(german.Id, DemoData.Elena).ReadSubmissionAsync();
        var pending = await Maria.SubmitAsync(german.Id).ReadSubmissionAsync();

        var approved = await Elena.ApproveAsync(german.Id, pending.CurrentDecisionAttemptId).ReadSubmissionAsync();

        Assert.Equal("Approved", approved.Status);
    }

    [Fact]
    public async Task Unknown_submission_is_not_found()
    {
        var id = Guid.NewGuid();

        await Alice.Http.GetAsync($"/submissions/{id}").ShouldFailAsync(HttpStatusCode.NotFound, "not_found");
        await Alice.SubmitAsync(id).ShouldFailAsync(HttpStatusCode.NotFound, "not_found");
        await Alice.Http.GetAsync("/submissions/not-a-guid").ShouldFailAsync(HttpStatusCode.NotFound, "not_found");
    }

    [Fact]
    public async Task Reviewer_and_recipient_choices_are_limited_to_the_editors_country()
    {
        var reviewers = await Elena.ReadAsync<NamedBody[]>($"/countries/{DemoData.Bulgaria}/reviewers");
        var reviewerIds = reviewers.Select(r => r.Id).ToList();
        Assert.Contains(DemoData.Bob, reviewerIds);
        Assert.Contains(DemoData.George, reviewerIds);
        Assert.DoesNotContain(DemoData.Elena, reviewerIds);
        Assert.DoesNotContain(DemoData.John, reviewerIds);
        Assert.DoesNotContain(DemoData.Alice, reviewerIds);

        var recipients = await Alice.ReadAsync<NamedBody[]>($"/countries/{DemoData.Bulgaria}/recipients");
        Assert.Equal([DemoData.PlovdivOffice, DemoData.SofiaArchive], recipients.Select(r => r.Id));

        foreach (var list in new[] { "reviewers", "recipients" })
        {
            foreach (var user in new[] { Bob, Maria })
            {
                await user.Http.GetAsync($"/countries/{DemoData.Bulgaria}/{list}")
                    .ShouldFailAsync(HttpStatusCode.Forbidden, "forbidden");
            }
        }
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    public async Task Header_authentication_cannot_start_outside_development(string environment)
    {
        await using var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.UseEnvironment(environment));

        var exception = Assert.Throws<InvalidOperationException>(() => factory.Server);

        Assert.Contains("No authentication is configured", exception.Message);
    }
}
