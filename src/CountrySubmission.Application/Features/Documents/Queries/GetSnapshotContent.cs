using CountrySubmission.Application.Abstractions;
using CountrySubmission.Application.Common;
using CountrySubmission.Domain.Entities;

namespace CountrySubmission.Application.Features.Documents.Queries;

public sealed record GetSnapshotContentQuery(Guid SubmissionId, Guid SnapshotId);

public sealed record SnapshotContent(DocumentContent Document, string ContentHash);

public sealed class GetSnapshotContentHandler(SubmissionAccess access, ISubmissionReadStore readStore)
{
    public async Task<DocumentContent> HandleAsync(GetSnapshotContentQuery query, CancellationToken cancellationToken)
    {
        await access.AuthorizeReadAsync(query.SubmissionId, SubmissionOperation.DownloadSnapshot, cancellationToken);

        var snapshot = await readStore.FindSnapshotContentAsync(query.SubmissionId, query.SnapshotId, cancellationToken)
            ?? throw new ResourceNotFoundException("Snapshot");

        // Better to fail loudly than to hand out a document that is not the one that was submitted.
        return DocumentSnapshot.ComputeHash(snapshot.Document.Content) == snapshot.ContentHash
            ? snapshot.Document
            : throw new DocumentIntegrityException(query.SnapshotId);
    }
}
