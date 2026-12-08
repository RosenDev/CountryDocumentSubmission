using CountrySubmission.Common.Infrastructure.Exceptions;
using CountrySubmission.Submissions.Contracts.Models;
using CountrySubmission.Submissions.Domain.Exceptions;

namespace CountrySubmission.Submissions.Domain;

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

    internal void Withdraw(Guid editorId, DateTimeOffset withdrawnAt) =>
        Close(DecisionOutcome.Withdrawn, editorId, withdrawnAt);

    private void Decide(DecisionOutcome outcome, Guid reviewerId, DateTimeOffset decidedAt)
    {
        if (reviewerId != AssignedReviewerId)
        {
            throw new AccessDeniedException("Only the Reviewer assigned to this attempt may decide it.");
        }

        Close(outcome, reviewerId, decidedAt);
    }

    private void Close(DecisionOutcome outcome, Guid actorId, DateTimeOffset closedAt)
    {
        if (Outcome != DecisionOutcome.Pending)
        {
            throw new BusinessRuleViolationException(
                SubmissionErrorCodes.DecisionAttemptMismatch,
                "This decision attempt has already been closed.");
        }

        Outcome = outcome;
        DecidedBy = actorId;
        DecidedAt = closedAt;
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

        if (trimmed.Any(c => char.IsControl(c) && c is not ('\r' or '\n' or '\t')))
        {
            throw new InvalidInputException(
                SubmissionErrorCodes.ReturnReasonInvalid,
                "The return reason contains unsupported control characters.");
        }

        return trimmed;
    }
}
