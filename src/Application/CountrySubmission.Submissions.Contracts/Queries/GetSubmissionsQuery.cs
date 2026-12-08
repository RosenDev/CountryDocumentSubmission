using CountrySubmission.Submissions.Contracts.Models;
using MediatR;

namespace CountrySubmission.Submissions.Contracts.Queries;

public sealed record GetSubmissionsQuery(Guid? CountryId, SubmissionStatus? Status, PageRequest Page)
    : IRequest<PagedResult<SubmissionDto>>;
