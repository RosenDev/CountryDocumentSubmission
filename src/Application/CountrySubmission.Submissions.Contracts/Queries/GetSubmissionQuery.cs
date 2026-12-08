using CountrySubmission.Submissions.Contracts.Models;
using MediatR;

namespace CountrySubmission.Submissions.Contracts.Queries;

public sealed record GetSubmissionQuery(Guid SubmissionId) : IRequest<SubmissionDetailsDto>;
