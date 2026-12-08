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

public sealed class ApiFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17-alpine").Build();

    public WebApplicationFactory<Program> Factory { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync();

        Factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder
            .UseEnvironment(InfrastructureRegistrationExtensions.IntegrationTestEnvironment)
            .UseSetting("Database:ConnectionString", _container.GetConnectionString())
            .UseSetting("Database:ApplyMigrationsOnStartup", "true")
            .UseSetting("Database:SeedDemoData", "true")
            .ConfigureLogging(logging => logging.ClearProviders()));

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

    public async Task<int> ExecuteSqlAsync(string sql)
    {
        var connectionString = new NpgsqlConnectionStringBuilder(_container.GetConnectionString())
        {
            SearchPath = SubmissionDbContext.Schema
        };
        await using var connection = new NpgsqlConnection(connectionString.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        return await command.ExecuteNonQueryAsync();
    }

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

    internal async Task<Guid> CreateCountryAsync(string code)
    {
        var countryId = Guid.NewGuid();
        await ExecuteSqlAsync($"""INSERT INTO "Countries" VALUES ('{countryId}', '{code}', 'Test country {code}')""");
        return countryId;
    }

    internal Task RevokeRoleAsync(Guid userId, Guid countryId, CountryRole role) => ExecuteSqlAsync(
        $"""
        DELETE FROM "UserCountryRoles"
        WHERE "UserId" = '{userId}' AND "CountryId" = '{countryId}' AND "Role" = '{role}'
        """);
}
