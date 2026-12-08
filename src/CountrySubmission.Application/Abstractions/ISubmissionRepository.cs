using CountrySubmission.Domain.Entities;

namespace CountrySubmission.Application.Abstractions;

/// <summary>Write side: loads the aggregate with only the parts a given operation needs.</summary>
public interface ISubmissionRepository
{
    void Add(Submission submission);

    Task<Submission?> GetAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Includes the working document and its content.</summary>
    Task<Submission?> GetWithDraftAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Includes the undecided attempt, if there is one. Decided attempts are not loaded.</summary>
    Task<Submission?> GetWithPendingAttemptAsync(Guid id, CancellationToken cancellationToken);
}
