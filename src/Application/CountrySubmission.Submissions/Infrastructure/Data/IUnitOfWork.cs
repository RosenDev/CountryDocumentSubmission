namespace CountrySubmission.Submissions.Infrastructure.Data;

internal interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
