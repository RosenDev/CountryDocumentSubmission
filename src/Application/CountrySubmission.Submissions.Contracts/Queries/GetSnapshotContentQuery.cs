using CountrySubmission.Submissions.Contracts.Models;
using MediatR;

namespace CountrySubmission.Submissions.Contracts.Queries;

public sealed record GetSnapshotContentQuery(Guid SubmissionId, Guid SnapshotId) : IRequest<DocumentContent>;
