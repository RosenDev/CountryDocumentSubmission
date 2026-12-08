using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using CountrySubmission.IntegrationTests.Infrastructure;
using CountrySubmission.Submissions.Infrastructure.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CountrySubmission.IntegrationTests;

public sealed class HostingTests(ApiFixture fixture) : IntegrationTest(fixture)
{
    [Fact]
    public async Task Health_endpoint_is_public_and_checks_the_database()
    {
        Assert.Equal("Healthy", await Fixture.Factory.CreateClient().GetStringAsync("/health"));

        await using var broken = Fixture.Factory.WithWebHostBuilder(builder => builder
            .UseSetting("Database:ConnectionString", "Host=127.0.0.1;Port=1;Timeout=1")
            .UseSetting("Database:ApplyMigrationsOnStartup", "false")
            .UseSetting("Database:SeedDemoData", "false"));
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await broken.CreateClient().GetAsync("/health")).StatusCode);
    }

    [Fact]
    public async Task Missing_connection_string_is_reported_at_startup()
    {
        await using var misconfigured = Fixture.Factory.WithWebHostBuilder(builder => builder
            .UseSetting("Database:ConnectionString", ""));

        var exception = Assert.Throws<OptionsValidationException>(() => misconfigured.Server);

        Assert.Contains("ConnectionString", exception.Message);
    }

    [Fact]
    public async Task Migrations_match_the_model() =>
        Assert.False(await Fixture.QueryDbAsync(db => Task.FromResult(db.Database.HasPendingModelChanges())));

    [Fact]
    public async Task Demo_data_can_be_seeded_repeatedly()
    {
        static Task<int> CountDemoUsers(SubmissionDbContext db) =>
            db.Users.CountAsync(u => u.DisplayName.Contains("BG") || u.DisplayName.Contains("DE"));

        var before = await Fixture.QueryDbAsync(CountDemoUsers);
        await Fixture.QueryDbAsync(async db =>
        {
            await DemoData.SeedAsync(db, CancellationToken.None);
            await DemoData.SeedAsync(db, CancellationToken.None);
            return true;
        });

        Assert.Equal(6, before);
        Assert.Equal(before, await Fixture.QueryDbAsync(CountDemoUsers));
    }

    [Fact]
    public async Task OpenApi_document_describes_the_api_in_development_only()
    {
        await using var development = Fixture.Factory.WithWebHostBuilder(builder => builder.UseEnvironment("Development"));
        var client = development.CreateClient();

        using var document = JsonDocument.Parse(await client.GetStringAsync("/openapi/v1.json"));
        var operations = document.RootElement.GetProperty("paths").EnumerateObject()
            .SelectMany(path => path.Value.EnumerateObject())
            .ToList();
        Assert.Equal(16, operations.Count);
        Assert.All(operations, operation => Assert.Contains(
            operation.Value.GetProperty("responses").EnumerateObject(),
            response => response.Name is "200" or "201" && response.Value.TryGetProperty("content", out _)));
        Assert.True(document.RootElement.GetProperty("components").GetProperty("securitySchemes").TryGetProperty("Development", out _));
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/swagger/index.html")).StatusCode);

        Assert.Equal(HttpStatusCode.NotFound, (await Alice.Http.GetAsync("/openapi/v1.json")).StatusCode);
    }

    [Fact]
    public async Task Oversized_upload_without_a_declared_length_is_cut_off_by_the_server()
    {
        // Needs a real Kestrel server: the in-memory test server does not enforce body limits.
        var id = (await Alice.CreateAsync(DemoData.Bulgaria).ReadSubmissionAsync()).Id;
        await using var kestrel = Fixture.Factory.WithWebHostBuilder(_ => { });
        kestrel.UseKestrel(0);
        kestrel.StartServer();
        var alice = new ApiClient(kestrel.CreateClient(), DemoData.Alice);

        // A plain socket, because HttpClient does not read the response until it has sent the whole body.
        // This announces a 64 MB chunk, sends just over the limit, and expects an answer without sending the rest.
        using var tcp = new TcpClient();
        await tcp.ConnectAsync(alice.Http.BaseAddress!.Host, alice.Http.BaseAddress.Port);
        await using var stream = tcp.GetStream();
        await stream.WriteAsync(Encoding.ASCII.GetBytes(string.Join("\r\n",
            $"PUT /submissions/{id}/document HTTP/1.1",
            "Host: localhost",
            $"X-User-Id: {DemoData.Alice}",
            "Content-Type: multipart/form-data; boundary=b",
            "Transfer-Encoding: chunked",
            "",
            "4000000",
            "--b",
            "Content-Disposition: form-data; name=\"file\"; filename=\"a.pdf\"",
            "",
            "")));
        await stream.WriteAsync(TestDocuments.PdfOfSize((10 * 1024 * 1024) + (65 * 1024)));

        using var reader = new StreamReader(stream);
        var statusLine = await reader.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(20));
        Assert.Equal("HTTP/1.1 413 Payload Too Large", statusLine);
        Assert.Null((await Alice.GetAsync(id)).DraftDocument);

        // Chunked encoding itself is fine as long as the document is within the limit.
        alice.Http.DefaultRequestHeaders.TransferEncodingChunked = true;
        await alice.UploadAsync(id, TestDocuments.PdfOfSize(10 * 1024 * 1024)).ReadSubmissionAsync();
    }
}
