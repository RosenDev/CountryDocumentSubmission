using CountrySubmission.Submissions.Contracts.Models;
using MediatR;

namespace CountrySubmission.Submissions.Contracts.Commands;

public sealed record ReturnSubmissionCommand(Guid SubmissionId, Guid DecisionAttemptId, string Reason)
    : IRequest<SubmissionDto>;
