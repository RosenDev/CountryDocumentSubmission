using CountrySubmission.Application.Abstractions;
using CountrySubmission.Domain.Entities;
using CountrySubmission.Domain.Enums;
using CountrySubmission.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CountrySubmission.Infrastructure.Repositories;

internal sealed class SubmissionRepository(SubmissionDbContext dbContext) : ISubmissionRepository
{
    public void Add(Submission submission) => dbContext.Submissions.Add(submission);

    public Task<Submission?> GetAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Submissions.SingleOrDefaultAsync(s => s.Id == id, cancellationToken);

    // Token and draft come from one SQL statement, so a draft can never be paired with a newer or older token.
    public Task<Submission?> GetWithDraftAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Submissions
            .Include(s => s.DraftDocument)
            .SingleOrDefaultAsync(s => s.Id == id, cancellationToken);

    public Task<Submission?> GetWithPendingAttemptAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Submissions
            .Include(s => s.DecisionAttempts.Where(a => a.Outcome == DecisionOutcome.Pending))
            .SingleOrDefaultAsync(s => s.Id == id, cancellationToken);
}
