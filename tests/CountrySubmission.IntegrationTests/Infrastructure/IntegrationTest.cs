using CountrySubmission.Submissions.Infrastructure.Data;

namespace CountrySubmission.IntegrationTests.Infrastructure;

/// <summary>Base class with the demo users and shortcuts that reach a given status through the public API.</summary>
public abstract class IntegrationTest(ApiFixture fixture)
{
    protected ApiFixture Fixture { get; } = fixture;

    protected ApiClient Alice => field ??= ClientFor(DemoData.Alice);

    protected ApiClient Bob => field ??= ClientFor(DemoData.Bob);

    protected ApiClient George => field ??= ClientFor(DemoData.George);

    protected ApiClient Maria => field ??= ClientFor(DemoData.Maria);

    protected ApiClient John => field ??= ClientFor(DemoData.John);

    protected ApiClient Elena => field ??= ClientFor(DemoData.Elena);

    protected virtual ApiClient ClientFor(Guid userId) => Fixture.ClientFor(userId);

    /// <summary>Owned by Alice in Bulgaria, with document "A" and Bob assigned.</summary>
    protected async Task<SubmissionBody> ReadyToSubmitAsync()
    {
        var submission = await Alice.CreateAsync(DemoData.Bulgaria).ReadSubmissionAsync();
        await Alice.UploadAsync(submission.Id, TestDocuments.Pdf("A")).ReadSubmissionAsync();
        return await Alice.AssignAsync(submission.Id, DemoData.Bob).ReadSubmissionAsync();
    }

    protected async Task<SubmissionBody> PendingReviewAsync() =>
        await Alice.SubmitAsync((await ReadyToSubmitAsync()).Id).ReadSubmissionAsync();

    protected async Task<SubmissionBody> ReturnedAsync()
    {
        var pending = await PendingReviewAsync();
        return await Bob.ReturnAsync(pending.Id, pending.CurrentDecisionAttemptId).ReadSubmissionAsync();
    }

    protected async Task<SubmissionBody> ApprovedAsync()
    {
        var pending = await PendingReviewAsync();
        return await Bob.ApproveAsync(pending.Id, pending.CurrentDecisionAttemptId).ReadSubmissionAsync();
    }

    protected async Task<SubmissionBody> CompletedAsync() =>
        await Alice.DistributeAsync((await ApprovedAsync()).Id, DemoData.SofiaArchive).ReadSubmissionAsync();

    protected Task<SubmissionBody> InStatusAsync(string status) => status switch
    {
        "Draft" => ReadyToSubmitAsync(),
        "PendingReview" => PendingReviewAsync(),
        "ReturnedForRevision" => ReturnedAsync(),
        "Approved" => ApprovedAsync(),
        "Completed" => CompletedAsync(),
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, null)
    };
}
