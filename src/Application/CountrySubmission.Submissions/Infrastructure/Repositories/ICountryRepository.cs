using CountrySubmission.Submissions.Contracts.Models;
using CountrySubmission.Submissions.Domain;

namespace CountrySubmission.Submissions.Infrastructure.Repositories;

internal interface ICountryRepository
{
    Task<UserCountryRole?> FindRoleAsync(
        Guid userId,
        Guid countryId,
        CountryRole role,
        CancellationToken cancellationToken);

    Task<Recipient?> FindRecipientAsync(Guid recipientId, CancellationToken cancellationToken);

    Task<IReadOnlyList<ReviewerDto>> ListReviewersAsync(
        Guid countryId,
        Guid excludedUserId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<RecipientDto>> ListRecipientsAsync(Guid countryId, CancellationToken cancellationToken);
}
