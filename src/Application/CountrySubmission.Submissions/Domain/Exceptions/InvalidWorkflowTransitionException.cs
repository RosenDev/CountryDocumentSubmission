using CountrySubmission.Common.Infrastructure.Exceptions;
using CountrySubmission.Submissions.Contracts.Models;

namespace CountrySubmission.Submissions.Domain.Exceptions;

internal sealed class InvalidWorkflowTransitionException(SubmissionStatus status, WorkflowAction action)
    : BusinessRuleViolationException(
        SubmissionErrorCodes.InvalidWorkflowTransition,
        $"Action '{action}' is not allowed while the submission is '{status}'.")
{
    public SubmissionStatus Status { get; } = status;

    public WorkflowAction Action { get; } = action;
}
