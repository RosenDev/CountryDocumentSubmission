using CountrySubmission.Submissions.Contracts.Models;
using MediatR;

namespace CountrySubmission.Submissions.Contracts.Commands;

public sealed record CompleteDistributionCommand(Guid SubmissionId, Guid RecipientId) : IRequest<SubmissionDto>;
