using CountrySubmission.Submissions.Contracts.Models;
using CountrySubmission.Submissions.Contracts.Queries;
using CountrySubmission.Submissions.Infrastructure.Repositories;
using CountrySubmission.Submissions.Services.Authorization;
using MediatR;

namespace CountrySubmission.Submissions.Integrations.Audit;

internal sealed class GetAuditHistoryQueryHandler(SubmissionAccess access, ISubmissionReadRepository submissions)
    : IRequestHandler<GetAuditHistoryQuery, PagedResult<AuditEntryDto>>
{
    public async Task<PagedResult<AuditEntryDto>> Handle(
        GetAuditHistoryQuery query,
        CancellationToken cancellationToken)
    {
        await access.EnsureCanReadAsync(query.SubmissionId, SubmissionOperation.ReadAudit, cancellationToken);
        return await submissions.ListAuditEntriesAsync(query.SubmissionId, query.Page, cancellationToken);
    }
}
