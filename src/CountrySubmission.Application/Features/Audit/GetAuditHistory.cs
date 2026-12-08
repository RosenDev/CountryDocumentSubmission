using CountrySubmission.Application.Abstractions;
using CountrySubmission.Application.Common;
using CountrySubmission.Domain.Enums;

namespace CountrySubmission.Application.Features.Audit;

public sealed record GetAuditHistoryQuery(Guid SubmissionId, PageRequest Page);

public sealed record AuditEntryDto(
    Guid Id,
    int Sequence,
    Guid ActorId,
    string ActorName,
    AuditAction Action,
    SubmissionStatus? PreviousStatus,
    SubmissionStatus NewStatus,
    Guid? SnapshotId,
    Guid? DecisionAttemptId,
    DateTimeOffset OccurredAt,
    IReadOnlyDictionary<string, string> Details);

public sealed class GetAuditHistoryHandler(SubmissionAccess access, ISubmissionReadStore readStore)
{
    public async Task<PagedResult<AuditEntryDto>> HandleAsync(
        GetAuditHistoryQuery query,
        CancellationToken cancellationToken)
    {
        await access.AuthorizeReadAsync(query.SubmissionId, SubmissionOperation.ReadAudit, cancellationToken);
        return await readStore.ListAuditEntriesAsync(query.SubmissionId, query.Page, cancellationToken);
    }
}
