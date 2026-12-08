using CountrySubmission.Submissions.Contracts.Models;
using MediatR;

namespace CountrySubmission.Submissions.Contracts.Commands;

public sealed record ApproveSubmissionCommand(Guid SubmissionId, Guid DecisionAttemptId) : IRequest<SubmissionDto>;
