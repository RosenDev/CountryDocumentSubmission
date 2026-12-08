using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace CountrySubmission.IntegrationTests.Infrastructure;

/// <summary>The API as one user sees it. Methods return raw responses so that tests can assert failures too.</summary>
public sealed class ApiClient
{
    public ApiClient(HttpClient http, Guid userId)
    {
        Http = http;
        Http.DefaultRequestHeaders.Add("X-User-Id", userId.ToString());
    }

    public HttpClient Http { get; }

    public Task<HttpResponseMessage> CreateAsync(Guid countryId) =>
        Http.PostAsJsonAsync("/submissions", new { countryId });

    public Task<HttpResponseMessage> UploadAsync(
        Guid id,
        byte[] content,
        string fileName = "decision.pdf",
        string contentType = TestDocuments.PdfType)
    {
        var file = new ByteArrayContent(content);
        file.Headers.ContentType = MediaTypeHeaderValue.Parse(contentType);
        return Http.PutAsync($"/submissions/{id}/document", new MultipartFormDataContent { { file, "file", fileName } });
    }

    public Task<HttpResponseMessage> AssignAsync(Guid id, Guid reviewerId) =>
        Http.PutAsJsonAsync($"/submissions/{id}/reviewer", new { reviewerId });

    public Task<HttpResponseMessage> SubmitAsync(Guid id) => Http.PostAsync($"/submissions/{id}/submit", null);

    public Task<HttpResponseMessage> ApproveAsync(Guid id, Guid? decisionAttemptId) =>
        Http.PostAsJsonAsync($"/submissions/{id}/approve", new { decisionAttemptId });

    public Task<HttpResponseMessage> ReturnAsync(Guid id, Guid? decisionAttemptId, string? reason = "Please revise.") =>
        Http.PostAsJsonAsync($"/submissions/{id}/return", new { decisionAttemptId, reason });

    public Task<HttpResponseMessage> DistributeAsync(Guid id, Guid recipientId) =>
        Http.PostAsJsonAsync($"/submissions/{id}/distribution", new { recipientId });

    public Task<HttpResponseMessage> DownloadSnapshotAsync(Guid id, Guid snapshotId) =>
        Http.GetAsync($"/submissions/{id}/snapshots/{snapshotId}/content");

    public Task<SubmissionBody> GetAsync(Guid id) => ReadAsync<SubmissionBody>($"/submissions/{id}");

    public Task<SnapshotBody[]> SnapshotsAsync(Guid id) => ReadAsync<SnapshotBody[]>($"/submissions/{id}/snapshots");

    public Task<AttemptBody[]> AttemptsAsync(Guid id) => ReadAsync<AttemptBody[]>($"/submissions/{id}/decision-attempts");

    public async Task<AuditBody[]> AuditAsync(Guid id) =>
        (await ReadAsync<PageBody<AuditBody>>($"/submissions/{id}/audit")).Items;

    public async Task<T> ReadAsync<T>(string url)
    {
        using var response = await Http.GetAsync(url);
        return await response.ReadOkAsync<T>();
    }
}
