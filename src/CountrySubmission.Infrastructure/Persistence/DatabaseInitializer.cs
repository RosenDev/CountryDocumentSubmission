using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CountrySubmission.Infrastructure.Persistence;

public static class DatabaseInitializer
{
    /// <summary>Prepares the database before the API accepts requests.</summary>
    public static async Task InitializeDatabaseAsync(
        this IServiceProvider services,
        bool applyMigrations,
        bool seedDemoData,
        CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<SubmissionDbContext>();

        if (applyMigrations)
        {
            await dbContext.Database.MigrateAsync(cancellationToken);
        }

        if (seedDemoData)
        {
            await DemoData.SeedAsync(dbContext, cancellationToken);
        }
    }
}
