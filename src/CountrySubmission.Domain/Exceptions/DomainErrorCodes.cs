namespace CountrySubmission.Domain.Exceptions;

/// <summary>Stable, machine-readable error codes. They are part of the public API contract.</summary>
public static class DomainErrorCodes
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
    public const string DocumentTooLarge = "document_too_large";
    public const string UnsupportedDocumentFormat = "unsupported_document_format";
    public const string Forbidden = "forbidden";
}
