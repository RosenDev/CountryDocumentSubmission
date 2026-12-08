using CountrySubmission.Submissions.Contracts.Models;
using CountrySubmission.Submissions.Domain;
using CountrySubmission.Submissions.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CountrySubmission.Submissions.Infrastructure.Repositories;

internal sealed class CountryRepository(SubmissionDbContext dbContext) : ICountryRepository
{
    public Task<UserCountryRole?> FindRoleAsync(
        Guid userId,
        Guid countryId,
        CountryRole role,
        CancellationToken cancellationToken) =>
        dbContext.UserCountryRoles
            .AsNoTracking()
            .SingleOrDefaultAsync(
                r => r.UserId == userId && r.CountryId == countryId && r.Role == role,
                cancellationToken);

    public Task<Recipient?> FindRecipientAsync(Guid recipientId, CancellationToken cancellationToken) =>
        dbContext.Recipients.AsNoTracking().SingleOrDefaultAsync(r => r.Id == recipientId, cancellationToken);

    public async Task<IReadOnlyList<ReviewerDto>> ListReviewersAsync(
        Guid countryId,
        Guid excludedUserId,
        CancellationToken cancellationToken) =>
        await (
            from role in dbContext.UserCountryRoles
            join user in dbContext.Users on role.UserId equals user.Id
            where role.CountryId == countryId && role.Role == CountryRole.Reviewer && user.Id != excludedUserId
            orderby user.DisplayName, user.Id
            select new ReviewerDto(user.Id, user.DisplayName))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<RecipientDto>> ListRecipientsAsync(
        Guid countryId,
        CancellationToken cancellationToken) =>
        await dbContext.Recipients
            .Where(r => r.CountryId == countryId)
            .OrderBy(r => r.DisplayName)
            .ThenBy(r => r.Id)
            .Select(r => new RecipientDto(r.Id, r.DisplayName))
            .ToListAsync(cancellationToken);
}
