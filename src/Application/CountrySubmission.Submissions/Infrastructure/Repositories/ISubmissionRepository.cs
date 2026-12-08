using CountrySubmission.Submissions.Domain;

namespace CountrySubmission.Submissions.Infrastructure.Repositories;

internal interface ISubmissionRepository
{
    void Add(Submission submission);

    Task<Submission?> GetAsync(Guid id, CancellationToken cancellationToken);

    Task<Submission?> GetWithDraftAsync(Guid id, CancellationToken cancellationToken);

    Task<Submission?> GetWithPendingAttemptAsync(Guid id, CancellationToken cancellationToken);
}
