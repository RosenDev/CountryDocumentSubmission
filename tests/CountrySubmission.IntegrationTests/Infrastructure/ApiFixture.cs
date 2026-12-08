using CountrySubmission.Common.Infrastructure;
using CountrySubmission.IntegrationTests.Infrastructure;
using CountrySubmission.Submissions.Domain;
using CountrySubmission.Submissions.Infrastructure.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(ApiFixture))]

namespace CountrySubmission.IntegrationTests.Infrastructure;

/// <summary>
/// One PostgreSQL container and one API host for the whole run, using the real migrations. Tests stay independent
/// because each creates its own submissions, and its own users where it changes roles or counts results.
/// </summary>
public sealed class ApiFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17-alpine").Build();

    public WebApplicationFactory<Program> Factory { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync();

        Factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder
            .UseEnvironment(InfrastructureExtensions.IntegrationTestEnvironment)
            .UseSetting("Database:ConnectionString", _container.GetConnectionString())
            .UseSetting("Database:ApplyMigrationsOnStartup", "true")
            .UseSetting("Database:SeedDemoData", "true")
            .ConfigureLogging(logging => logging.ClearProviders()));

        // Starts the host now, so that migrations have run before the first test.
        _ = Factory.Server;
    }

    public async ValueTask DisposeAsync()
    {
        await Factory.DisposeAsync();
        await _container.DisposeAsync();
    }

    public ApiClient ClientFor(Guid userId) => new(Factory.CreateClient(), userId);

    internal async Task<T> QueryDbAsync<T>(Func<SubmissionDbContext, Task<T>> query)
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        return await query(scope.ServiceProvider.GetRequiredService<SubmissionDbContext>());
    }

    /// <summary>Runs SQL directly, as someone bypassing the application would.</summary>
    public async Task<int> ExecuteSqlAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(_container.GetConnectionString());
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        return await command.ExecuteNonQueryAsync();
    }

    /// <summary>A user no other test knows about.</summary>
    internal async Task<Guid> CreateUserAsync(params (Guid CountryId, CountryRole Role)[] roles)
    {
        var userId = Guid.NewGuid();
        await ExecuteSqlAsync($"""INSERT INTO "Users" ("Id", "DisplayName") VALUES ('{userId}', 'Test user')""");
        foreach (var (countryId, role) in roles)
        {
            await ExecuteSqlAsync($"""INSERT INTO "UserCountryRoles" VALUES ('{userId}', '{countryId}', '{role}')""");
        }

        return userId;
    }

    internal Task RevokeRoleAsync(Guid userId, Guid countryId, CountryRole role) => ExecuteSqlAsync(
        $"""
        DELETE FROM "UserCountryRoles"
        WHERE "UserId" = '{userId}' AND "CountryId" = '{countryId}' AND "Role" = '{role}'
        """);
}
