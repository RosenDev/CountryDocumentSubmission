using CountrySubmission.Application.Abstractions;
using CountrySubmission.Application.Common;

namespace CountrySubmission.Application.Features.Documents.Queries;

public sealed record GetDocumentSnapshotsQuery(Guid SubmissionId);

/// <param name="Id">Snapshot identifier, used to download the content.</param>
/// <param name="Version">1 for the first submission, then increasing by one per resubmission.</param>
/// <param name="FileName">File name at the time of submission.</param>
/// <param name="ContentType">Verified media type.</param>
/// <param name="FileSize">Size in bytes.</param>
/// <param name="ContentHash">Lower-case hexadecimal SHA-256 of the content.</param>
/// <param name="IsApproved">Whether this is the snapshot that was approved.</param>
/// <param name="CreatedBy">The Editor who submitted it.</param>
/// <param name="CreatedAt">When it was submitted, in UTC.</param>
public sealed record DocumentSnapshotDto(
    Guid Id,
    int Version,
    string FileName,
    string ContentType,
    int FileSize,
    string ContentHash,
    bool IsApproved,
    Guid CreatedBy,
    DateTimeOffset CreatedAt);

public sealed class GetDocumentSnapshotsHandler(SubmissionAccess access, ISubmissionReadStore readStore)
{
    public async Task<IReadOnlyList<DocumentSnapshotDto>> HandleAsync(
        GetDocumentSnapshotsQuery query,
        CancellationToken cancellationToken)
    {
        await access.AuthorizeReadAsync(query.SubmissionId, SubmissionOperation.ReadSnapshots, cancellationToken);
        return await readStore.ListSnapshotsAsync(query.SubmissionId, cancellationToken);
    }
}
