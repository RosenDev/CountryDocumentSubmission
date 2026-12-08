using CountrySubmission.Submissions.Contracts.Models;
using CountrySubmission.Submissions.Contracts.Queries;
using CountrySubmission.Submissions.Infrastructure.Repositories;
using CountrySubmission.Submissions.Services.Authorization;
using MediatR;

namespace CountrySubmission.Submissions.Integrations.Submissions;

internal sealed class GetDecisionAttemptsQueryHandler(SubmissionAccess access, ISubmissionReadRepository submissions)
    : IRequestHandler<GetDecisionAttemptsQuery, IReadOnlyList<DecisionAttemptDto>>
{
    public async Task<IReadOnlyList<DecisionAttemptDto>> Handle(
        GetDecisionAttemptsQuery query,
        CancellationToken cancellationToken)
    {
        await access.EnsureCanReadAsync(
            query.SubmissionId,
            SubmissionOperation.ReadDecisionAttempts,
            cancellationToken);
        return await submissions.ListDecisionAttemptsAsync(query.SubmissionId, cancellationToken);
    }
}
