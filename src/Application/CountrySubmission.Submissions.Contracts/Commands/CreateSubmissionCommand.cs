using CountrySubmission.Submissions.Contracts.Models;
using MediatR;

namespace CountrySubmission.Submissions.Contracts.Commands;

public sealed record CreateSubmissionCommand(Guid CountryId) : IRequest<SubmissionDto>;
