using CountrySubmission.Submissions.Contracts.Models;
using MediatR;

namespace CountrySubmission.Submissions.Contracts.Commands;

public sealed record AssignReviewerCommand(Guid SubmissionId, Guid ReviewerId) : IRequest<SubmissionDto>;
