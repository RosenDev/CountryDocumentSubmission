using System.Net;
using System.Net.Http.Json;

namespace CountrySubmission.IntegrationTests.Infrastructure;

public static class HttpResponseExtensions
{
    public static async Task<T> ReadOkAsync<T>(this HttpResponseMessage response)
    {
        Assert.True(
            response.IsSuccessStatusCode,
            $"Expected success but got {(int)response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<T>())!;
    }

    public static async Task<SubmissionBody> ReadSubmissionAsync(this Task<HttpResponseMessage> request) =>
        await (await request).ReadOkAsync<SubmissionBody>();

    /// <summary>Checks status and error code, and that the body is a proper problem document.</summary>
    public static async Task<ProblemBody> ShouldFailAsync(
        this Task<HttpResponseMessage> request,
        HttpStatusCode status,
        string code)
    {
        var response = await request;
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == status, $"Expected {(int)status} but got {(int)response.StatusCode}: {text}");
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var problem = (await response.Content.ReadFromJsonAsync<ProblemBody>())!;
        Assert.Equal(code, problem.Code);
        Assert.Equal((int)status, problem.Status);
        return problem;
    }
}
