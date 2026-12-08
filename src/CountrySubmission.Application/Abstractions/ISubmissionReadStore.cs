using CountrySubmission.Application.Common;
using CountrySubmission.Application.Features.Audit;
using CountrySubmission.Application.Features.Documents.Queries;
using CountrySubmission.Application.Features.Submissions;
using CountrySubmission.Application.Features.Submissions.Queries;
using CountrySubmission.Domain.Enums;

namespace CountrySubmission.Application.Abstractions;

/// <summary>Read side: untracked projections straight to DTOs. Binary content is read only by the content methods.</summary>
public interface ISubmissionReadStore
{
    /// <summary>The minimal facts needed to authorize access to a submission.</summary>
    Task<SubmissionResource?> FindResourceAsync(Guid submissionId, CancellationToken cancellationToken);

    /// <summary>Only submissions the user may read; the restriction is part of the SQL query.</summary>
    Task<PagedResult<SubmissionSummary>> ListAccessibleAsync(
        Guid userId,
        Guid? countryId,
        SubmissionStatus? status,
        PageRequest page,
        CancellationToken cancellationToken);

    Task<SubmissionReadModel?> FindDetailsAsync(Guid submissionId, CancellationToken cancellationToken);

    Task<IReadOnlyList<DecisionAttemptDto>> ListDecisionAttemptsAsync(Guid submissionId, CancellationToken cancellationToken);

    Task<IReadOnlyList<DocumentSnapshotDto>> ListSnapshotsAsync(Guid submissionId, CancellationToken cancellationToken);

    Task<PagedResult<AuditEntryDto>> ListAuditEntriesAsync(
        Guid submissionId,
        PageRequest page,
        CancellationToken cancellationToken);

    Task<DocumentContent?> FindDraftContentAsync(Guid submissionId, CancellationToken cancellationToken);

    /// <summary>Returns nothing when the snapshot exists but belongs to another submission.</summary>
    Task<SnapshotContent?> FindSnapshotContentAsync(
        Guid submissionId,
        Guid snapshotId,
        CancellationToken cancellationToken);
}
