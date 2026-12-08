using CountrySubmission.Submissions.Contracts.Models;
using MediatR;

namespace CountrySubmission.Submissions.Contracts.Queries;

public sealed record GetDecisionAttemptsQuery(Guid SubmissionId) : IRequest<IReadOnlyList<DecisionAttemptDto>>;
