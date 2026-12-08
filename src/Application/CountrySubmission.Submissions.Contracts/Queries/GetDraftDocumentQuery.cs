using CountrySubmission.Submissions.Contracts.Models;
using MediatR;

namespace CountrySubmission.Submissions.Contracts.Queries;

public sealed record GetDraftDocumentQuery(Guid SubmissionId) : IRequest<DocumentContent>;
