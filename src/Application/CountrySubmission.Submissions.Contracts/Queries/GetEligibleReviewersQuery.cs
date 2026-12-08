using CountrySubmission.Submissions.Contracts.Models;
using MediatR;

namespace CountrySubmission.Submissions.Contracts.Queries;

public sealed record GetEligibleReviewersQuery(Guid CountryId) : IRequest<IReadOnlyList<ReviewerDto>>;
