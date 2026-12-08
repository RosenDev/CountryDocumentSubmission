using CountrySubmission.Submissions.Contracts.Models;
using MediatR;

namespace CountrySubmission.Submissions.Contracts.Queries;

public sealed record GetDocumentSnapshotsQuery(Guid SubmissionId) : IRequest<IReadOnlyList<DocumentSnapshotDto>>;
