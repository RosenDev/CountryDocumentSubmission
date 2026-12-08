using CountrySubmission.Common.Infrastructure.Authentication;
using CountrySubmission.Submissions.Contracts.Models;
using CountrySubmission.Submissions.Contracts.Queries;
using CountrySubmission.Submissions.Infrastructure.Repositories;
using MediatR;

namespace CountrySubmission.Submissions.Integrations.Submissions;

internal sealed class GetSubmissionsQueryHandler(ISubmissionReadRepository submissions, ICurrentUser currentUser)
    : IRequestHandler<GetSubmissionsQuery, PagedResult<SubmissionDto>>
{
    public Task<PagedResult<SubmissionDto>> Handle(
        GetSubmissionsQuery query,
        CancellationToken cancellationToken) =>
        submissions.ListAccessibleAsync(currentUser.Id, query.CountryId, query.Status, query.Page, cancellationToken);
}
