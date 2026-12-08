using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using CountrySubmission.IntegrationTests.Infrastructure;
using CountrySubmission.Submissions.Infrastructure.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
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

    [Theory]
    [InlineData(null)]
    [InlineData("application/json")]
    [InlineData("multipart/form-data")]
    [InlineData("multipart/form-data; boundary=b")]
    [InlineData("application/x-www-form-urlencoded")]
    [InlineData("text/plain")]
    public async Task Empty_request_never_causes_a_server_error(string? contentType)
    {
        var submission = await ReadyToSubmitAsync();
        var endpoints = Fixture.Factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>();

        foreach (var endpoint in endpoints.Where(e => e.Metadata.GetMetadata<HttpMethodMetadata>() is not null))
        {
            var method = endpoint.Metadata.GetRequiredMetadata<HttpMethodMetadata>().HttpMethods[0];
            var url = endpoint.RoutePattern.RawText!
                .Replace("{id:guid}", submission.Id.ToString())
                .Replace("{snapshotId:guid}", Guid.NewGuid().ToString());
            using var request = new HttpRequestMessage(new HttpMethod(method), url) { Content = new ByteArrayContent([]) };
            if (contentType is not null)
            {
                request.Content.Headers.ContentType = MediaTypeHeaderValue.Parse(contentType);
            }

            using var response = await Alice.Http.SendAsync(request);

            Assert.True((int)response.StatusCode < 500, $"{method} {url} returned {(int)response.StatusCode}");
        }
    }

    [Fact]
    public async Task Migrations_match_the_model() =>
        Assert.False(await Fixture.QueryDbAsync(db => Task.FromResult(db.Database.HasPendingModelChanges())));

    [Fact]
    public async Task All_database_objects_are_in_the_schema_of_the_application()
    {
        var objectsInPublicSchema = await Fixture.QueryDbAsync(db => db.Database
            .SqlQuery<int>($"""
                SELECT (
                    (SELECT count(*) FROM pg_class WHERE relnamespace = 'public'::regnamespace) +
                    (SELECT count(*) FROM pg_proc WHERE pronamespace = 'public'::regnamespace))::int AS "Value"
                """)
            .SingleAsync());

        Assert.Equal(0, objectsInPublicSchema);
    }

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
        Assert.Equal(17, operations.Count);
        Assert.All(operations, operation =>
            Assert.False(string.IsNullOrWhiteSpace(operation.Value.GetProperty("summary").GetString())));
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
        var id = (await Alice.CreateAsync(DemoData.Bulgaria).ReadSubmissionAsync()).Id;
        await using var kestrel = Fixture.Factory.WithWebHostBuilder(_ => { });
        kestrel.UseKestrel(0);
        kestrel.StartServer();
        var alice = new ApiClient(kestrel.CreateClient(), DemoData.Alice);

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

        alice.Http.DefaultRequestHeaders.TransferEncodingChunked = true;
        await alice.UploadAsync(id, TestDocuments.PdfOfSize(10 * 1024 * 1024)).ReadSubmissionAsync();
    }
}
