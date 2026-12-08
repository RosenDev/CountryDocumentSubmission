using CountrySubmission.Domain.Enums;

namespace CountrySubmission.Domain.Exceptions;

public sealed class InvalidWorkflowTransitionException(SubmissionStatus status, WorkflowAction action)
    : BusinessRuleViolationException(
        DomainErrorCodes.InvalidWorkflowTransition,
        $"Action '{action}' is not allowed while the submission is '{status}'.")
{
    public SubmissionStatus Status { get; } = status;

    public WorkflowAction Action { get; } = action;
}
