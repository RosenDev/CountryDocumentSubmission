using CountrySubmission.Common.Infrastructure.Exceptions;
using CountrySubmission.Submissions.Contracts.Models;
using CountrySubmission.Submissions.Domain.Exceptions;

namespace CountrySubmission.Submissions.Domain;

/// <summary>One round of review: which snapshot went to which Reviewer, and what they decided.</summary>
internal sealed class DecisionAttempt
{
    public const int MaxReturnReasonLength = 2000;

    private DecisionAttempt()
    {
    }

    internal DecisionAttempt(
        DocumentSnapshot snapshot,
        int attemptNumber,
        Guid assignedReviewerId,
        Guid submittedBy,
        DateTimeOffset submittedAt)
    {
        Id = Guid.CreateVersion7();
        SubmissionId = snapshot.SubmissionId;
        SnapshotId = snapshot.Id;
        AttemptNumber = attemptNumber;
        AssignedReviewerId = assignedReviewerId;
        SubmittedBy = submittedBy;
        SubmittedAt = submittedAt;
        Outcome = DecisionOutcome.Pending;
    }

    public Guid Id { get; private set; }

    public Guid SubmissionId { get; private set; }

    public Guid SnapshotId { get; private set; }

    public int AttemptNumber { get; private set; }

    /// <summary>The Reviewer at the time of submission. Later reassignments do not rewrite it.</summary>
    public Guid AssignedReviewerId { get; private set; }

    public Guid SubmittedBy { get; private set; }

    public DateTimeOffset SubmittedAt { get; private set; }

    public DecisionOutcome Outcome { get; private set; }

    public Guid? DecidedBy { get; private set; }

    public DateTimeOffset? DecidedAt { get; private set; }

    public string? ReturnReason { get; private set; }

    internal void Approve(Guid reviewerId, DateTimeOffset decidedAt) =>
        Decide(DecisionOutcome.Approved, reviewerId, decidedAt);

    internal void Return(Guid reviewerId, string reason, DateTimeOffset decidedAt)
    {
        var validReason = NormalizeReason(reason);
        Decide(DecisionOutcome.Returned, reviewerId, decidedAt);
        ReturnReason = validReason;
    }

    private void Decide(DecisionOutcome outcome, Guid reviewerId, DateTimeOffset decidedAt)
    {
        if (Outcome != DecisionOutcome.Pending)
        {
            throw new BusinessRuleViolationException(
                SubmissionErrorCodes.DecisionAttemptMismatch,
                "This decision attempt has already been decided.");
        }

        if (reviewerId != AssignedReviewerId)
        {
            throw new AccessDeniedException("Only the Reviewer assigned to this attempt may decide it.");
        }

        Outcome = outcome;
        DecidedBy = reviewerId;
        DecidedAt = decidedAt;
    }

    private static string NormalizeReason(string? reason)
    {
        var trimmed = reason?.Trim() ?? string.Empty;

        if (trimmed.Length is 0 or > MaxReturnReasonLength)
        {
            throw new InvalidInputException(
                SubmissionErrorCodes.ReturnReasonInvalid,
                $"A return reason of 1 to {MaxReturnReasonLength} characters is required.");
        }

        // PostgreSQL text cannot hold NUL, and other control codes have no place in a reason.
        if (trimmed.Any(c => char.IsControl(c) && c is not ('\r' or '\n' or '\t')))
        {
            throw new InvalidInputException(
                SubmissionErrorCodes.ReturnReasonInvalid,
                "The return reason contains unsupported control characters.");
        }

        return trimmed;
    }
}
