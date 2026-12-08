using CountrySubmission.Submissions.Contracts.Models;
using CountrySubmission.Submissions.Services.Authorization;

namespace CountrySubmission.Submissions.Infrastructure.Repositories;

internal interface ISubmissionReadRepository
{
    Task<SubmissionResource?> FindResourceAsync(Guid submissionId, CancellationToken cancellationToken);

    Task<PagedResult<SubmissionDto>> ListAccessibleAsync(
        Guid userId,
        Guid? countryId,
        SubmissionStatus? status,
        PageRequest page,
        CancellationToken cancellationToken);

    Task<SubmissionReadModel?> FindDetailsAsync(Guid submissionId, CancellationToken cancellationToken);

    Task<IReadOnlyList<DecisionAttemptDto>> ListDecisionAttemptsAsync(
        Guid submissionId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<DocumentSnapshotDto>> ListSnapshotsAsync(Guid submissionId, CancellationToken cancellationToken);

    Task<PagedResult<AuditEntryDto>> ListAuditEntriesAsync(
        Guid submissionId,
        PageRequest page,
        CancellationToken cancellationToken);

    Task<DocumentContent?> FindDraftContentAsync(Guid submissionId, CancellationToken cancellationToken);

    Task<SnapshotContent?> FindSnapshotContentAsync(
        Guid submissionId,
        Guid snapshotId,
        CancellationToken cancellationToken);
}
