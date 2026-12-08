using CountrySubmission.Application.Abstractions;
using CountrySubmission.Application.Common;
using CountrySubmission.Domain.Enums;

namespace CountrySubmission.Application.Features.Submissions.Queries;

public sealed record GetDecisionAttemptsQuery(Guid SubmissionId);

public sealed record DecisionAttemptDto(
    Guid Id,
    int AttemptNumber,
    Guid SnapshotId,
    Guid AssignedReviewerId,
    Guid SubmittedBy,
    DateTimeOffset SubmittedAt,
    DecisionOutcome Outcome,
    Guid? DecidedBy,
    DateTimeOffset? DecidedAt,
    string? ReturnReason);

public sealed class GetDecisionAttemptsHandler(SubmissionAccess access, ISubmissionReadStore readStore)
{
    public async Task<IReadOnlyList<DecisionAttemptDto>> HandleAsync(
        GetDecisionAttemptsQuery query,
        CancellationToken cancellationToken)
    {
        await access.AuthorizeReadAsync(query.SubmissionId, SubmissionOperation.ReadDecisionAttempts, cancellationToken);
        return await readStore.ListDecisionAttemptsAsync(query.SubmissionId, cancellationToken);
    }
}
