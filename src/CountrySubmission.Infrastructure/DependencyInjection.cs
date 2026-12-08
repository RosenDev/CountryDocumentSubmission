using CountrySubmission.Application.Abstractions;
using CountrySubmission.Infrastructure.Identity;
using CountrySubmission.Infrastructure.Persistence;
using CountrySubmission.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CountrySubmission.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddDbContext<SubmissionDbContext>((provider, options) =>
        {
            var connectionString = provider.GetRequiredService<IConfiguration>().GetConnectionString("Database")
                ?? throw new InvalidOperationException("Connection string 'Database' is not configured.");

            // No automatic retries: a workflow transition must be re-validated, not blindly replayed.
            options.UseNpgsql(connectionString);
        });

        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<SubmissionDbContext>());
        services.AddScoped<ISubmissionRepository, SubmissionRepository>();
        services.AddScoped<ISubmissionReadStore, SubmissionReadStore>();
        services.AddScoped<ICountryDirectory, CountryDirectory>();

        services.AddHealthChecks().AddDbContextCheck<SubmissionDbContext>("database");

        return services;
    }
}
