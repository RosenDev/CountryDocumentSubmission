using CountrySubmission.Application.Features.Distribution;
using CountrySubmission.Application.Features.Reviewers;
using CountrySubmission.Domain.Entities;
using CountrySubmission.Domain.Enums;

namespace CountrySubmission.Application.Abstractions;

/// <summary>Trusted reference data: who exists, which roles they hold where, and who can receive documents.</summary>
public interface ICountryDirectory
{
    Task<User?> FindUserAsync(Guid userId, CancellationToken cancellationToken);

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
