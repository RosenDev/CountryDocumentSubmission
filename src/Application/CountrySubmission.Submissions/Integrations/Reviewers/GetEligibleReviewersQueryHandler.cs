using CountrySubmission.Common.Infrastructure.Authentication;
using CountrySubmission.Submissions.Contracts.Models;
using CountrySubmission.Submissions.Contracts.Queries;
using CountrySubmission.Submissions.Infrastructure.Repositories;
using CountrySubmission.Submissions.Services.Authorization;
using MediatR;

namespace CountrySubmission.Submissions.Integrations.Reviewers;

internal sealed class GetEligibleReviewersQueryHandler(
    SubmissionAccess access,
    ICountryRepository countries,
    ICurrentUser currentUser)
    : IRequestHandler<GetEligibleReviewersQuery, IReadOnlyList<ReviewerDto>>
{
    public async Task<IReadOnlyList<ReviewerDto>> Handle(
        GetEligibleReviewersQuery query,
        CancellationToken cancellationToken)
    {
        await access.EnsureIsEditorAsync(query.CountryId, cancellationToken);

        // Editors cannot review their own submissions, so the caller is never an eligible choice.
        return await countries.ListReviewersAsync(query.CountryId, currentUser.Id, cancellationToken);
    }
}
