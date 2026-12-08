namespace CountrySubmission.Common.Infrastructure.Authentication;

public interface IUserDirectory
{
    Task<UserIdentity?> FindUserAsync(Guid userId, CancellationToken cancellationToken);
}
