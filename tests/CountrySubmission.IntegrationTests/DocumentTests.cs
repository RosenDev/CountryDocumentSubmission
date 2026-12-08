using System.Net;
using System.Text;
using CountrySubmission.IntegrationTests.Infrastructure;
using CountrySubmission.Submissions.Domain;
using CountrySubmission.Submissions.Infrastructure.Data;

namespace CountrySubmission.IntegrationTests;

public sealed class DocumentTests(ApiFixture fixture) : IntegrationTest(fixture)
{
    private const int Limit = 10 * 1024 * 1024;

    [Fact]
    public async Task Draft_can_be_uploaded_replaced_and_downloaded()
    {
        var id = await CreateAsync();
        await Alice.UploadAsync(id, TestDocuments.Pdf("A"), "first.pdf").ReadSubmissionAsync();
        await Alice.UploadAsync(id, TestDocuments.Docx(), "second.docx", TestDocuments.DocxType).ReadSubmissionAsync();

        var draft = (await Alice.GetAsync(id)).DraftDocument!;
        Assert.Equal(
            ("second.docx", TestDocuments.DocxType, TestDocuments.Docx().Length, DemoData.Alice),
            (draft.FileName, draft.ContentType, draft.FileSize, draft.UpdatedBy));

        using var download = await Alice.Http.GetAsync($"/submissions/{id}/document");
        Assert.Equal(TestDocuments.Docx(), await download.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task Draft_that_was_never_uploaded_is_not_found()
    {
        var id = await CreateAsync();

        await Alice.Http.GetAsync($"/submissions/{id}/document").ShouldFailAsync(HttpStatusCode.NotFound, "not_found");
    }

    [Fact]
    public async Task Snapshot_is_downloaded_with_safe_headers_and_its_original_name()
    {
        var id = await CreateAsync();
        await Alice.UploadAsync(id, TestDocuments.Pdf(), "решение 2026.pdf").ReadSubmissionAsync();
        await Alice.AssignAsync(id, DemoData.Bob).ReadSubmissionAsync();
        await Alice.SubmitAsync(id).ReadSubmissionAsync();
        var snapshot = (await Bob.SnapshotsAsync(id)).Single();

        using var response = await Bob.DownloadSnapshotAsync(id, snapshot.Id);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(TestDocuments.PdfType, response.Content.Headers.ContentType!.MediaType);
        Assert.Equal("attachment", response.Content.Headers.ContentDisposition!.DispositionType);
        Assert.Equal("решение 2026.pdf", response.Content.Headers.ContentDisposition.FileNameStar);
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.True(response.Headers.CacheControl!.NoStore);
        Assert.Equal(
            snapshot.ContentHash,
            DocumentSnapshot.ComputeHash(await response.Content.ReadAsByteArrayAsync()));
    }

    [Fact]
    public async Task Snapshot_keeps_its_content_after_the_draft_is_replaced()
    {
        var returned = await ReturnedAsync();
        var snapshot = (await Alice.SnapshotsAsync(returned.Id)).Single();

        await Alice.UploadAsync(returned.Id, TestDocuments.Pdf("B"), "b.pdf").ReadSubmissionAsync();

        Assert.Equal(snapshot, (await Alice.SnapshotsAsync(returned.Id)).Single());
        using var download = await Alice.DownloadSnapshotAsync(returned.Id, snapshot.Id);
        Assert.Equal(TestDocuments.Pdf("A"), await download.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task Snapshot_of_another_submission_is_not_found()
    {
        var first = await PendingReviewAsync();
        var second = await PendingReviewAsync();
        var snapshotOfSecond = (await Alice.SnapshotsAsync(second.Id)).Single();

        await Alice.DownloadSnapshotAsync(first.Id, snapshotOfSecond.Id)
            .ShouldFailAsync(HttpStatusCode.NotFound, "not_found");
        await Alice.DownloadSnapshotAsync(first.Id, Guid.NewGuid())
            .ShouldFailAsync(HttpStatusCode.NotFound, "not_found");
    }

    [Fact]
    public async Task Document_of_exactly_10_megabytes_is_accepted_and_submitted()
    {
        var id = await CreateAsync();
        var content = TestDocuments.PdfOfSize(Limit);

        await Alice.UploadAsync(id, content).ReadSubmissionAsync();
        await Alice.AssignAsync(id, DemoData.Bob).ReadSubmissionAsync();
        await Alice.SubmitAsync(id).ReadSubmissionAsync();

        var snapshot = (await Bob.SnapshotsAsync(id)).Single();
        using var download = await Bob.DownloadSnapshotAsync(id, snapshot.Id);
        Assert.Equal(content, await download.Content.ReadAsByteArrayAsync());
    }

    [Theory]
    [InlineData(Limit + 1)]
    [InlineData(Limit + (1024 * 1024))]
    public async Task Larger_document_is_rejected_with_413(int size)
    {
        var id = await CreateAsync();

        await Alice.UploadAsync(id, TestDocuments.PdfOfSize(size))
            .ShouldFailAsync(HttpStatusCode.RequestEntityTooLarge, "document_too_large");
        Assert.Null((await Alice.GetAsync(id)).DraftDocument);
    }

    [Theory]
    [InlineData("notes.txt", "text/plain", "plain text")]
    [InlineData("page.pdf", "application/pdf", "<html>not a pdf</html>")]
    [InlineData("page.pdf", "text/html", "%PDF-1.4")]
    [InlineData("fake.docx", TestDocuments.DocxType, "PK\u0003\u0004 not really a zip")]
    public async Task Unsupported_document_is_rejected_with_415(string fileName, string contentType, string content)
    {
        var id = await CreateAsync();

        await Alice.UploadAsync(id, Encoding.UTF8.GetBytes(content), fileName, contentType)
            .ShouldFailAsync(HttpStatusCode.UnsupportedMediaType, "unsupported_document_format");
        Assert.Null((await Alice.GetAsync(id)).DraftDocument);
    }

    [Fact]
    public async Task Rejected_replacement_keeps_the_previous_draft()
    {
        var submission = await ReadyToSubmitAsync();

        await Alice.UploadAsync(submission.Id, "text"u8.ToArray())
            .ShouldFailAsync(HttpStatusCode.UnsupportedMediaType, "unsupported_document_format");

        Assert.Equal(
            TestDocuments.Pdf("A"),
            await Alice.Http.GetByteArrayAsync($"/submissions/{submission.Id}/document"));
    }

    [Fact]
    public async Task Empty_missing_and_malformed_uploads_are_rejected()
    {
        var id = await CreateAsync();
        var url = $"/submissions/{id}/document";

        await Alice.UploadAsync(id, []).ShouldFailAsync(HttpStatusCode.BadRequest, "document_empty");

        await Alice.Http.PutAsync(url, new MultipartFormDataContent { { new StringContent("x"), "other" } })
            .ShouldFailAsync(HttpStatusCode.BadRequest, "invalid_request");

        var truncated = new StringContent("--b\r\nContent-Disposition: form-data; name=\"file\"");
        truncated.Headers.ContentType = new("multipart/form-data") { Parameters = { new("boundary", "b") } };
        await Alice.Http.PutAsync(url, truncated).ShouldFailAsync(HttpStatusCode.BadRequest, "invalid_request");

        var noBoundary = new StringContent("x");
        noBoundary.Headers.ContentType = new("multipart/form-data");
        await Alice.Http.PutAsync(url, noBoundary).ShouldFailAsync(HttpStatusCode.BadRequest, "invalid_request");

        await Alice.Http.PutAsync(url, new StringContent("{}", Encoding.UTF8, "application/json"))
            .ShouldFailAsync(HttpStatusCode.UnsupportedMediaType, "unsupported_media_type");
    }

    [Fact]
    public async Task Upload_without_a_selected_file_is_rejected()
    {
        var url = $"/submissions/{await CreateAsync()}/document";

        var problem = await Alice.Http.PutAsync(url, null).ShouldFailAsync(HttpStatusCode.BadRequest, "invalid_request");
        Assert.Equal("One or more validation errors occurred.", problem.Title);

        var withoutContentType = new ByteArrayContent(TestDocuments.Pdf());
        await Alice.Http.PutAsync(url, withoutContentType).ShouldFailAsync(HttpStatusCode.BadRequest, "invalid_request");
    }

    [Fact]
    public async Task Client_path_in_the_file_name_is_discarded()
    {
        var id = await CreateAsync();

        await Alice.UploadAsync(id, TestDocuments.Pdf(), "../../secret/report.pdf").ReadSubmissionAsync();

        Assert.Equal("report.pdf", (await Alice.GetAsync(id)).DraftDocument!.FileName);
    }

    [Fact]
    public async Task Errors_are_readable_even_when_the_client_accepts_only_pdf()
    {
        var pending = await PendingReviewAsync();
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/submissions/{pending.Id}/snapshots/{Guid.NewGuid()}/content");
        request.Headers.Accept.ParseAdd(TestDocuments.PdfType);

        await Alice.Http.SendAsync(request).ShouldFailAsync(HttpStatusCode.NotFound, "not_found");

        using var wrongMethod = new HttpRequestMessage(HttpMethod.Delete, $"/submissions/{pending.Id}");
        wrongMethod.Headers.Accept.ParseAdd("text/html");
        await Alice.Http.SendAsync(wrongMethod).ShouldFailAsync(HttpStatusCode.MethodNotAllowed, "method_not_allowed");

        using var anonymous = new HttpRequestMessage(HttpMethod.Get, "/submissions");
        anonymous.Headers.Accept.ParseAdd(TestDocuments.PdfType);
        await Fixture.Factory.CreateClient().SendAsync(anonymous)
            .ShouldFailAsync(HttpStatusCode.Unauthorized, "unauthenticated");
    }

    private async Task<Guid> CreateAsync() => (await Alice.CreateAsync(DemoData.Bulgaria).ReadSubmissionAsync()).Id;
}
