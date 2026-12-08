namespace CountrySubmission.Common.Infrastructure.Authentication;

/// <summary>Finds the person behind an identifier. Implemented by the application that owns the users.</summary>
public interface IUserDirectory
{
    Task<UserIdentity?> FindUserAsync(Guid userId, CancellationToken cancellationToken);
}
