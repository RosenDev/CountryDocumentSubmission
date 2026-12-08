using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CountrySubmission.Infrastructure.Persistence;

/// <summary>Used by "dotnet ef" only, so that creating a migration does not start the API.</summary>
internal sealed class SubmissionDbContextFactory : IDesignTimeDbContextFactory<SubmissionDbContext>
{
    public SubmissionDbContext CreateDbContext(string[] args)
    {
        // Adding migrations needs no database. "database update" needs the variable, or --connection.
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Database") ?? "Host=localhost";

        return new SubmissionDbContext(
            new DbContextOptionsBuilder<SubmissionDbContext>().UseNpgsql(connectionString).Options);
    }
}
