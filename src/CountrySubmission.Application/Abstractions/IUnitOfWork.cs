namespace CountrySubmission.Application.Abstractions;

/// <summary>Implemented directly by the EF Core DbContext. One call commits one business operation atomically.</summary>
public interface IUnitOfWork
{
    /// <exception cref="Common.ConcurrencyConflictException">Another request changed the same submission first.</exception>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
