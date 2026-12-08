using CountrySubmission.Submissions.Contracts.Models;
using CountrySubmission.Submissions.Contracts.Queries;
using CountrySubmission.Submissions.Infrastructure.Repositories;
using CountrySubmission.Submissions.Services.Authorization;
using MediatR;

namespace CountrySubmission.Submissions.Integrations.Distributions;

internal sealed class GetRecipientsQueryHandler(SubmissionAccess access, ICountryRepository countries)
    : IRequestHandler<GetRecipientsQuery, IReadOnlyList<RecipientDto>>
{
    public async Task<IReadOnlyList<RecipientDto>> Handle(
        GetRecipientsQuery query,
        CancellationToken cancellationToken)
    {
        await access.EnsureIsEditorAsync(query.CountryId, cancellationToken);
        return await countries.ListRecipientsAsync(query.CountryId, cancellationToken);
    }
}
