using CountrySubmission.Application.Abstractions;
using CountrySubmission.Application.Common;
using CountrySubmission.Domain.Enums;

namespace CountrySubmission.Application.Features.Submissions.Queries;

public sealed record GetSubmissionsQuery(Guid? CountryId, SubmissionStatus? Status, PageRequest Page);

public sealed class GetSubmissionsHandler(ISubmissionReadStore readStore, ICurrentUser currentUser)
{
    public Task<PagedResult<SubmissionSummary>> HandleAsync(
        GetSubmissionsQuery query,
        CancellationToken cancellationToken) =>
        readStore.ListAccessibleAsync(currentUser.Id, query.CountryId, query.Status, query.Page, cancellationToken);
}
