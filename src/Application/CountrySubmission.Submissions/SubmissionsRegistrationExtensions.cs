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

public static class SubmissionsRegistrationExtensions
{
    public static IServiceCollection AddSubmissions(this IServiceCollection services)
    {
        services.AddMediatR(configuration =>
            configuration.RegisterServicesFromAssembly(typeof(SubmissionsRegistrationExtensions).Assembly));

        services.AddDbContext<SubmissionDbContext>((provider, options) =>
            options.UseNpgsql(
                provider.GetRequiredService<IOptions<DatabaseOptions>>().Value.ConnectionString,
                SubmissionDbContext.ConfigureNpgsql));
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
