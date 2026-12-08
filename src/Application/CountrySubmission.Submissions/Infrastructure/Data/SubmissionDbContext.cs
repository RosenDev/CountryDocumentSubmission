using CountrySubmission.Common.Infrastructure.Exceptions;
using CountrySubmission.Submissions.Contracts.Models;
using CountrySubmission.Submissions.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;
using Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure;

namespace CountrySubmission.Submissions.Infrastructure.Data;

internal sealed class SubmissionDbContext(DbContextOptions<SubmissionDbContext> options)
    : DbContext(options), IUnitOfWork
{
    public const string Schema = "submissions";

    public DbSet<Country> Countries => Set<Country>();

    public DbSet<User> Users => Set<User>();

    public DbSet<UserCountryRole> UserCountryRoles => Set<UserCountryRole>();

    public DbSet<Recipient> Recipients => Set<Recipient>();

    public DbSet<Submission> Submissions => Set<Submission>();

    public DbSet<DraftDocument> DraftDocuments => Set<DraftDocument>();

    public DbSet<DocumentSnapshot> DocumentSnapshots => Set<DocumentSnapshot>();

    public DbSet<DecisionAttempt> DecisionAttempts => Set<DecisionAttempt>();

    public DbSet<Distribution> Distributions => Set<Distribution>();

    public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        EnsureHistoryIsAppendOnly();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override async Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        EnsureHistoryIsAppendOnly();

        try
        {
            return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }
        catch (Exception exception) when (IsConcurrencyConflict(exception))
        {
            throw new ConcurrencyConflictException(exception);
        }
    }

    public static void ConfigureNpgsql(NpgsqlDbContextOptionsBuilder options) =>
        options.MigrationsHistoryTable(HistoryRepository.DefaultTableName, Schema);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SubmissionDbContext).Assembly);
    }

    private static bool IsConcurrencyConflict(Exception exception) =>
        exception is DbUpdateConcurrencyException
        || exception.GetBaseException() is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation
                or PostgresErrorCodes.DeadlockDetected
                or PostgresErrorCodes.SerializationFailure
        };

    private static bool IsHistory(EntityEntry entry) => entry.Entity switch
    {
        IAppendOnly => true,
        DecisionAttempt => entry.State == EntityState.Deleted || IsDecided(entry),
        _ => false
    };

    private static bool IsDecided(EntityEntry attempt) =>
        attempt.Property(nameof(DecisionAttempt.Outcome)).OriginalValue is not DecisionOutcome.Pending;

    private void EnsureHistoryIsAppendOnly()
    {
        var rewritten = ChangeTracker.Entries()
            .Where(entry => entry.State is EntityState.Modified or EntityState.Deleted)
            .FirstOrDefault(IsHistory);

        if (rewritten is not null)
        {
            throw new InvalidOperationException(
                $"{rewritten.Metadata.ClrType.Name} records are history and cannot be changed or deleted.");
        }
    }
}
