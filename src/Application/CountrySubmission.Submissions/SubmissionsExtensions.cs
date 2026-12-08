using CountrySubmission.Common.Configuration;
using CountrySubmission.Common.Infrastructure.Authentication;
using CountrySubmission.Submissions.Infrastructure.Data;
using CountrySubmission.Submissions.Infrastructure.Repositories;
using CountrySubmission.Submissions.Services.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace CountrySubmission.Submissions;

/// <summary>
/// The only public type of this project. Everything else is internal and reached by sending the commands and queries
/// of the Contracts project through the mediator.
/// </summary>
public static class SubmissionsExtensions
{
    public static IServiceCollection AddSubmissions(this IServiceCollection services)
    {
        services.AddMediatR(configuration =>
            configuration.RegisterServicesFromAssembly(typeof(SubmissionsExtensions).Assembly));

        // No automatic retries: a workflow transition must be re-validated, not blindly replayed.
        services.AddDbContext<SubmissionDbContext>((provider, options) =>
            options.UseNpgsql(provider.GetRequiredService<IOptions<DatabaseOptions>>().Value.ConnectionString));
        services.AddHealthChecks().AddDbContextCheck<SubmissionDbContext>("database");

        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<SubmissionDbContext>());
        services.AddScoped<ISubmissionRepository, SubmissionRepository>();
        services.AddScoped<ISubmissionReadRepository, SubmissionReadRepository>();
        services.AddScoped<ICountryRepository, CountryRepository>();
        services.AddScoped<IUserDirectory, UserRepository>();

        services.AddScoped<SubmissionAccess>();
        services.AddScoped<IAuthorizationHandler, SubmissionAuthorizationHandler>();

        return services;
    }

    /// <summary>Prepares the database before the API accepts requests.</summary>
    public static async Task InitializeSubmissionsDatabaseAsync(
        this IServiceProvider services,
        CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var options = scope.ServiceProvider.GetRequiredService<IOptions<DatabaseOptions>>().Value;
        var dbContext = scope.ServiceProvider.GetRequiredService<SubmissionDbContext>();

        if (options.ApplyMigrationsOnStartup)
        {
            await dbContext.Database.MigrateAsync(cancellationToken);
        }

        if (options.SeedDemoData)
        {
            await DemoData.SeedAsync(dbContext, cancellationToken);
        }
    }
}
