using CountrySubmission.Submissions.Contracts.Models;
using MediatR;

namespace CountrySubmission.Submissions.Contracts.Queries;

public sealed record GetAuditHistoryQuery(Guid SubmissionId, PageRequest Page) : IRequest<PagedResult<AuditEntryDto>>;
