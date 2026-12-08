using CountrySubmission.Submissions.Domain;
using Microsoft.EntityFrameworkCore;

namespace CountrySubmission.Submissions.Infrastructure.Data;

/// <summary>Fictional people and organisations with fixed identifiers, for local development and tests.</summary>
internal static class DemoData
{
    public static readonly Guid Bulgaria = new("10000000-0000-0000-0000-000000000001");
    public static readonly Guid Germany = new("10000000-0000-0000-0000-000000000002");

    public static readonly Guid Alice = new("20000000-0000-0000-0000-000000000001");
    public static readonly Guid Bob = new("20000000-0000-0000-0000-000000000002");
    public static readonly Guid George = new("20000000-0000-0000-0000-000000000003");
    public static readonly Guid Maria = new("20000000-0000-0000-0000-000000000004");
    public static readonly Guid John = new("20000000-0000-0000-0000-000000000005");
    public static readonly Guid Elena = new("20000000-0000-0000-0000-000000000006");

    public static readonly Guid SofiaArchive = new("30000000-0000-0000-0000-000000000001");
    public static readonly Guid PlovdivOffice = new("30000000-0000-0000-0000-000000000002");
    public static readonly Guid BerlinArchive = new("30000000-0000-0000-0000-000000000003");

    /// <summary>Adds whatever is missing, so it can run on every start.</summary>
    public static async Task SeedAsync(SubmissionDbContext dbContext, CancellationToken cancellationToken)
    {
        await AddMissingAsync(dbContext, c => c.Id, cancellationToken,
            new Country(Bulgaria, "BG", "Bulgaria"),
            new Country(Germany, "DE", "Germany"));

        await AddMissingAsync(dbContext, u => u.Id, cancellationToken,
            new User(Alice, "Alice (BG Editor)"),
            new User(Bob, "Bob (BG Reviewer)"),
            new User(George, "George (BG Reviewer)"),
            new User(Maria, "Maria (DE Editor)"),
            new User(John, "John (DE Reviewer)"),
            new User(Elena, "Elena (BG Editor and Reviewer, DE Reviewer)"));

        await AddMissingAsync(dbContext, r => (r.UserId, r.CountryId, r.Role), cancellationToken,
            new UserCountryRole(Alice, Bulgaria, CountryRole.Editor),
            new UserCountryRole(Bob, Bulgaria, CountryRole.Reviewer),
            new UserCountryRole(George, Bulgaria, CountryRole.Reviewer),
            new UserCountryRole(Maria, Germany, CountryRole.Editor),
            new UserCountryRole(John, Germany, CountryRole.Reviewer),
            new UserCountryRole(Elena, Bulgaria, CountryRole.Editor),
            new UserCountryRole(Elena, Bulgaria, CountryRole.Reviewer),
            new UserCountryRole(Elena, Germany, CountryRole.Reviewer));

        await AddMissingAsync(dbContext, r => r.Id, cancellationToken,
            new Recipient(SofiaArchive, Bulgaria, "Fictional Sofia Archive"),
            new Recipient(PlovdivOffice, Bulgaria, "Fictional Plovdiv Office"),
            new Recipient(BerlinArchive, Germany, "Fictional Berlin Archive"));

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Reads the whole table, which is fine for a handful of demo rows.</summary>
    private static async Task AddMissingAsync<TEntity, TKey>(
        SubmissionDbContext dbContext,
        Func<TEntity, TKey> key,
        CancellationToken cancellationToken,
        params TEntity[] rows)
        where TEntity : class
    {
        var existingRows = await dbContext.Set<TEntity>().AsNoTracking().ToListAsync(cancellationToken);
        var existingKeys = existingRows.Select(key).ToHashSet();

        dbContext.AddRange(rows.Where(row => !existingKeys.Contains(key(row))));
    }
}
