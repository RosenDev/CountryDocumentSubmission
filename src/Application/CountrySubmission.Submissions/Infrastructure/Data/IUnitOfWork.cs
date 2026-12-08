using CountrySubmission.Common.Infrastructure.Exceptions;

namespace CountrySubmission.Submissions.Infrastructure.Data;

/// <summary>Implemented by the EF Core DbContext. One call commits one business operation atomically.</summary>
internal interface IUnitOfWork
{
    /// <exception cref="ConcurrencyConflictException">Another request changed the same submission first.</exception>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
