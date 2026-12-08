using CountrySubmission.Application.Abstractions;
using CountrySubmission.Application.Common;

namespace CountrySubmission.Application.Features.Reviewers;

public sealed record GetEligibleReviewersQuery(Guid CountryId);

public sealed record ReviewerDto(Guid Id, string DisplayName);

public sealed class GetEligibleReviewersHandler(
    SubmissionAccess access,
    ICountryDirectory directory,
    ICurrentUser currentUser)
{
    public async Task<IReadOnlyList<ReviewerDto>> HandleAsync(
        GetEligibleReviewersQuery query,
        CancellationToken cancellationToken)
    {
        await access.AuthorizeCountryAsync(query.CountryId, CountryOperation.ListReviewers);

        // Editors cannot review their own submissions, so the caller is never an eligible choice.
        return await directory.ListReviewersAsync(query.CountryId, currentUser.Id, cancellationToken);
    }
}
