using CountrySubmission.Application.Abstractions;
using CountrySubmission.Application.Common;

namespace CountrySubmission.Application.Features.Distribution;

public sealed record GetRecipientsQuery(Guid CountryId);

public sealed record RecipientDto(Guid Id, string DisplayName);

public sealed class GetRecipientsHandler(SubmissionAccess access, ICountryDirectory directory)
{
    public async Task<IReadOnlyList<RecipientDto>> HandleAsync(
        GetRecipientsQuery query,
        CancellationToken cancellationToken)
    {
        await access.AuthorizeCountryAsync(query.CountryId, CountryOperation.ListRecipients);
        return await directory.ListRecipientsAsync(query.CountryId, cancellationToken);
    }
}
