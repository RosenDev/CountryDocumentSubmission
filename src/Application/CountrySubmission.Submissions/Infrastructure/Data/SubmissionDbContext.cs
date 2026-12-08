using CountrySubmission.Common.Infrastructure.Exceptions;
using CountrySubmission.Submissions.Contracts.Models;
using CountrySubmission.Submissions.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Npgsql;

namespace CountrySubmission.Submissions.Infrastructure.Data;

internal sealed class SubmissionDbContext(DbContextOptions<SubmissionDbContext> options)
    : DbContext(options), IUnitOfWork
{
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

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SubmissionDbContext).Assembly);

    /// <summary>
    /// Two requests that read the same version collide here. EF Core sends inserts before updates, so the loser
    /// usually hits the unique audit sequence or attempt number first; the concurrency token catches every remaining
    /// case. Deadlock victims are included. For the caller it all means the same: somebody else was first.
    /// </summary>
    private static bool IsConcurrencyConflict(Exception exception) =>
        exception is DbUpdateConcurrencyException
        // The base exception, because Npgsql wraps transient errors such as deadlocks in an extra exception.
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

    /// <summary>First line of defence for immutable history. Database triggers are the second.</summary>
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
