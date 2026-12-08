using CountrySubmission.Common.Infrastructure.Exceptions;
using CountrySubmission.Submissions.Contracts.Models;
using CountrySubmission.Submissions.Domain.Exceptions;
using CountrySubmission.Submissions.Services;

namespace CountrySubmission.Submissions.Domain;

internal sealed class Submission
{
    private readonly List<DocumentSnapshot> _snapshots = [];
    private readonly List<DecisionAttempt> _decisionAttempts = [];
    private readonly List<AuditEntry> _auditEntries = [];
    private readonly List<Guid> _contributorIds = [];

    private Submission()
    {
    }

    public Guid Id { get; private set; }

    public Guid CountryId { get; private set; }

    public Guid EditorId { get; private set; }

    public Guid? AssignedReviewerId { get; private set; }

    public Guid? CurrentDecisionAttemptId { get; private set; }

    public Guid? ApprovedSnapshotId { get; private set; }

    public SubmissionStatus Status { get; private set; }

    public int AttemptCount { get; private set; }

    public int AuditEntryCount { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public Guid ConcurrencyToken { get; private set; }

    public DraftDocument? DraftDocument { get; private set; }

    public Distribution? Distribution { get; private set; }

    public IReadOnlyCollection<Guid> ContributorIds => _contributorIds.AsReadOnly();

    public IReadOnlyCollection<DocumentSnapshot> Snapshots => _snapshots.AsReadOnly();

    public IReadOnlyCollection<DecisionAttempt> DecisionAttempts => _decisionAttempts.AsReadOnly();

    public IReadOnlyCollection<AuditEntry> AuditEntries => _auditEntries.AsReadOnly();

    public static Submission Create(Guid countryId, Guid editorId, DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(countryId, Guid.Empty);
        ArgumentOutOfRangeException.ThrowIfEqual(editorId, Guid.Empty);

        var submission = new Submission
        {
            Id = Guid.CreateVersion7(),
            CountryId = countryId,
            EditorId = editorId,
            CreatedAt = now
        };

        submission.RecordChange(SubmissionStatus.Draft, AuditAction.SubmissionCreated, editorId, now, details: []);
        return submission;
    }

    public void UploadDocument(Guid actorId, DocumentFile file, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(file);
        EnsureActorIsNotAssignedReviewer(actorId);
        var nextStatus = SubmissionStateMachine.Next(Status, WorkflowAction.UploadDocument);

        var action = DraftDocument is null ? AuditAction.DocumentUploaded : AuditAction.DocumentReplaced;

        if (DraftDocument is null)
        {
            DraftDocument = new DraftDocument(Id, file, actorId, now);
        }
        else
        {
            DraftDocument.Replace(file, actorId, now);
        }

        RecordChange(nextStatus, action, actorId, now, new()
        {
            [AuditDetailKeys.FileName] = file.FileName,
            [AuditDetailKeys.FileSize] = file.Size.ToString()
        });
    }

    public void AssignReviewer(Guid actorId, Guid reviewerId, UserCountryRole? reviewerRole, DateTimeOffset now)
    {
        EnsureActorIsNotAssignedReviewer(actorId);
        var nextStatus = SubmissionStateMachine.Next(Status, WorkflowAction.AssignReviewer);
        EnsureReviewerIsEligible(actorId, reviewerId, reviewerRole);

        if (AssignedReviewerId == reviewerId)
        {
            return;
        }

        var action = AssignedReviewerId is null ? AuditAction.ReviewerAssigned : AuditAction.ReviewerReassigned;

        var details = new Dictionary<string, string> { [AuditDetailKeys.ReviewerId] = reviewerId.ToString() };
        if (AssignedReviewerId is { } previousReviewerId)
        {
            details[AuditDetailKeys.PreviousReviewerId] = previousReviewerId.ToString();
        }

        AssignedReviewerId = reviewerId;
        RecordChange(nextStatus, action, actorId, now, details);
    }

    public void SubmitForReview(Guid actorId, UserCountryRole? reviewerRole, DateTimeOffset now)
    {
        EnsureActorIsNotAssignedReviewer(actorId);
        var nextStatus = SubmissionStateMachine.Next(Status, WorkflowAction.SubmitForReview);

        if (DraftDocument is null)
        {
            throw new BusinessRuleViolationException(
                SubmissionErrorCodes.DocumentRequired,
                "Upload a document before submitting for review.");
        }

        if (AssignedReviewerId is not { } reviewerId)
        {
            throw new BusinessRuleViolationException(
                SubmissionErrorCodes.ReviewerRequired,
                "Assign a Reviewer before submitting for review.");
        }

        EnsureReviewerIsEligible(actorId, reviewerId, reviewerRole);

        AttemptCount++;
        var snapshot = new DocumentSnapshot(DraftDocument, AttemptCount, actorId, now);
        var attempt = new DecisionAttempt(snapshot, AttemptCount, reviewerId, actorId, now);
        _snapshots.Add(snapshot);
        _decisionAttempts.Add(attempt);
        CurrentDecisionAttemptId = attempt.Id;

        var action = AttemptCount == 1 ? AuditAction.SubmittedForReview : AuditAction.ResubmittedForReview;
        RecordChange(nextStatus, action, actorId, now, new()
        {
            [AuditDetailKeys.SnapshotVersion] = snapshot.Version.ToString(),
            [AuditDetailKeys.ReviewerId] = reviewerId.ToString()
        }, snapshot.Id, attempt.Id);
    }

    public void Approve(Guid actorId, Guid decisionAttemptId, DateTimeOffset now)
    {
        EnsureActorIsAssignedReviewer(actorId);
        var nextStatus = SubmissionStateMachine.Next(Status, WorkflowAction.Approve);
        var attempt = GetCurrentAttempt(decisionAttemptId);

        attempt.Approve(actorId, now);
        ApprovedSnapshotId = attempt.SnapshotId;

        RecordChange(nextStatus, AuditAction.Approved, actorId, now, new()
        {
            [AuditDetailKeys.SnapshotVersion] = attempt.AttemptNumber.ToString()
        }, attempt.SnapshotId, attempt.Id);
    }

    public void ReturnForRevision(Guid actorId, Guid decisionAttemptId, string reason, DateTimeOffset now)
    {
        EnsureActorIsAssignedReviewer(actorId);
        var nextStatus = SubmissionStateMachine.Next(Status, WorkflowAction.ReturnForRevision);
        var attempt = GetCurrentAttempt(decisionAttemptId);

        attempt.Return(actorId, reason, now);

        RecordChange(nextStatus, AuditAction.ReturnedForRevision, actorId, now, new()
        {
            [AuditDetailKeys.SnapshotVersion] = attempt.AttemptNumber.ToString(),
            [AuditDetailKeys.Reason] = attempt.ReturnReason!
        }, attempt.SnapshotId, attempt.Id);
    }

    public void WithdrawFromReview(Guid actorId, DateTimeOffset now)
    {
        EnsureActorIsNotAssignedReviewer(actorId);
        var nextStatus = SubmissionStateMachine.Next(Status, WorkflowAction.WithdrawFromReview);
        var attempt = GetCurrentAttempt(CurrentDecisionAttemptId);

        attempt.Withdraw(actorId, now);
        CurrentDecisionAttemptId = null;

        RecordChange(nextStatus, AuditAction.WithdrawnFromReview, actorId, now, new()
        {
            [AuditDetailKeys.SnapshotVersion] = attempt.AttemptNumber.ToString(),
            [AuditDetailKeys.ReviewerId] = attempt.AssignedReviewerId.ToString()
        }, attempt.SnapshotId, attempt.Id);
    }

    public void CompleteDistribution(Guid actorId, Recipient? recipient, DateTimeOffset now)
    {
        EnsureActorIsNotAssignedReviewer(actorId);
        var nextStatus = SubmissionStateMachine.Next(Status, WorkflowAction.CompleteDistribution);

        if (recipient is null || recipient.CountryId != CountryId)
        {
            throw new BusinessRuleViolationException(
                SubmissionErrorCodes.RecipientNotEligible,
                "The selected recipient is not available in the submission's country.");
        }

        var approvedSnapshotId = ApprovedSnapshotId
            ?? throw new InvalidOperationException("An approved submission must reference its approved snapshot.");

        Distribution = new Distribution(Id, recipient.Id, approvedSnapshotId, actorId, now);

        RecordChange(nextStatus, AuditAction.DistributionCompleted, actorId, now, new()
        {
            [AuditDetailKeys.RecipientId] = recipient.Id.ToString(),
            [AuditDetailKeys.RecipientName] = recipient.DisplayName
        }, approvedSnapshotId, CurrentDecisionAttemptId);
    }

    private void EnsureActorIsNotAssignedReviewer(Guid actorId)
    {
        if (actorId == AssignedReviewerId)
        {
            throw new AccessDeniedException("The assigned Reviewer cannot act as an Editor of the submission.");
        }
    }

    private void EnsureActorIsAssignedReviewer(Guid actorId)
    {
        if (actorId != AssignedReviewerId || _contributorIds.Contains(actorId))
        {
            throw new AccessDeniedException("Only the assigned Reviewer may decide on the submission.");
        }
    }

    private void EnsureReviewerIsEligible(Guid actorId, Guid reviewerId, UserCountryRole? role)
    {
        if (reviewerId == actorId || _contributorIds.Contains(reviewerId))
        {
            throw new BusinessRuleViolationException(
                SubmissionErrorCodes.ReviewerNotEligible,
                "Editors cannot review a submission they have worked on.");
        }

        var isCountryReviewer = role is { Role: CountryRole.Reviewer }
            && role.UserId == reviewerId
            && role.CountryId == CountryId;

        if (!isCountryReviewer)
        {
            throw new BusinessRuleViolationException(
                SubmissionErrorCodes.ReviewerNotEligible,
                "The selected user is not a Country Reviewer for the submission's country.");
        }
    }

    private DecisionAttempt GetCurrentAttempt(Guid? requestedAttemptId)
    {
        if (requestedAttemptId != CurrentDecisionAttemptId)
        {
            throw new BusinessRuleViolationException(
                SubmissionErrorCodes.DecisionAttemptMismatch,
                "The decision attempt is not the current one. Reload the submission and review the latest document.");
        }

        return _decisionAttempts.Find(a => a.Id == requestedAttemptId)
            ?? throw new InvalidOperationException("The current decision attempt is not loaded.");
    }

    private void RecordChange(
        SubmissionStatus nextStatus,
        AuditAction action,
        Guid actorId,
        DateTimeOffset now,
        Dictionary<string, string> details,
        Guid? snapshotId = null,
        Guid? decisionAttemptId = null)
    {
        SubmissionStatus? previousStatus = action == AuditAction.SubmissionCreated ? null : Status;

        Status = nextStatus;
        UpdatedAt = now;
        ConcurrencyToken = Guid.NewGuid();
        AuditEntryCount++;

        if (actorId != AssignedReviewerId && !_contributorIds.Contains(actorId))
        {
            _contributorIds.Add(actorId);
        }

        _auditEntries.Add(new AuditEntry(
            Id,
            AuditEntryCount,
            actorId,
            action,
            previousStatus,
            nextStatus,
            now,
            snapshotId,
            decisionAttemptId,
            details));
    }
}
