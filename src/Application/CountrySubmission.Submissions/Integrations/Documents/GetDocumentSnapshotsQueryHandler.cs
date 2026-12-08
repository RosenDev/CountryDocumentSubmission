using CountrySubmission.Submissions.Contracts.Models;
using CountrySubmission.Submissions.Contracts.Queries;
using CountrySubmission.Submissions.Infrastructure.Repositories;
using CountrySubmission.Submissions.Services.Authorization;
using MediatR;

namespace CountrySubmission.Submissions.Integrations.Documents;

internal sealed class GetDocumentSnapshotsQueryHandler(SubmissionAccess access, ISubmissionReadRepository submissions)
    : IRequestHandler<GetDocumentSnapshotsQuery, IReadOnlyList<DocumentSnapshotDto>>
{
    public async Task<IReadOnlyList<DocumentSnapshotDto>> Handle(
        GetDocumentSnapshotsQuery query,
        CancellationToken cancellationToken)
    {
        await access.EnsureCanReadAsync(query.SubmissionId, SubmissionOperation.ReadSnapshots, cancellationToken);
        return await submissions.ListSnapshotsAsync(query.SubmissionId, cancellationToken);
    }
}
