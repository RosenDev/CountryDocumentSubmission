using CountrySubmission.Common.Infrastructure.Exceptions;
using CountrySubmission.Submissions.Contracts.Models;
using CountrySubmission.Submissions.Contracts.Queries;
using CountrySubmission.Submissions.Domain;
using CountrySubmission.Submissions.Domain.Exceptions;
using CountrySubmission.Submissions.Infrastructure.Repositories;
using CountrySubmission.Submissions.Services.Authorization;
using MediatR;

namespace CountrySubmission.Submissions.Integrations.Documents;

internal sealed class GetSnapshotContentQueryHandler(SubmissionAccess access, ISubmissionReadRepository submissions)
    : IRequestHandler<GetSnapshotContentQuery, DocumentContent>
{
    public async Task<DocumentContent> Handle(GetSnapshotContentQuery query, CancellationToken cancellationToken)
    {
        await access.EnsureCanReadAsync(query.SubmissionId, SubmissionOperation.DownloadSnapshot, cancellationToken);

        var snapshot = await submissions.FindSnapshotContentAsync(
                query.SubmissionId,
                query.SnapshotId,
                cancellationToken)
            ?? throw new ResourceNotFoundException("Snapshot");

        // Better to fail loudly than to hand out a document that is not the one that was submitted.
        return DocumentSnapshot.ComputeHash(snapshot.Document.Content) == snapshot.ContentHash
            ? snapshot.Document
            : throw new DocumentIntegrityException(query.SnapshotId);
    }
}
