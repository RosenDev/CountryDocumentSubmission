using CountrySubmission.Submissions.Contracts.Models;
using MediatR;

namespace CountrySubmission.Submissions.Contracts.Queries;

public sealed record GetRecipientsQuery(Guid CountryId) : IRequest<IReadOnlyList<RecipientDto>>;
