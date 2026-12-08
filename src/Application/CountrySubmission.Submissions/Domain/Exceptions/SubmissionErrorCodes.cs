namespace CountrySubmission.Submissions.Domain.Exceptions;

/// <summary>Error codes specific to submissions. They are part of the public API contract.</summary>
internal static class SubmissionErrorCodes
{
    public const string InvalidWorkflowTransition = "invalid_workflow_transition";
    public const string DocumentRequired = "document_required";
    public const string ReviewerRequired = "reviewer_required";
    public const string ReviewerNotEligible = "reviewer_not_eligible";
    public const string RecipientNotEligible = "recipient_not_eligible";
    public const string DecisionAttemptMismatch = "decision_attempt_mismatch";
    public const string ReturnReasonInvalid = "return_reason_invalid";
    public const string DocumentEmpty = "document_empty";
    public const string FileNameInvalid = "file_name_invalid";
}
