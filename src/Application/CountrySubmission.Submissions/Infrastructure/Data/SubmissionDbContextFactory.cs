using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CountrySubmission.Submissions.Infrastructure.Data;

internal sealed class SubmissionDbContextFactory : IDesignTimeDbContextFactory<SubmissionDbContext>
{
    public SubmissionDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("Database__ConnectionString") ?? "Host=localhost";

        return new SubmissionDbContext(
            new DbContextOptionsBuilder<SubmissionDbContext>().UseNpgsql(connectionString, SubmissionDbContext.ConfigureNpgsql).Options);
    }
}
