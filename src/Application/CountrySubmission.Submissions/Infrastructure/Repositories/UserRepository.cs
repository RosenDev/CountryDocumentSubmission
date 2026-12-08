using CountrySubmission.Common.Infrastructure.Authentication;
using CountrySubmission.Submissions.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CountrySubmission.Submissions.Infrastructure.Repositories;

internal sealed class UserRepository(SubmissionDbContext dbContext) : IUserDirectory
{
    public Task<UserIdentity?> FindUserAsync(Guid userId, CancellationToken cancellationToken) =>
        dbContext.Users
            .Where(u => u.Id == userId)
            .Select(u => new UserIdentity(u.Id, u.DisplayName))
            .SingleOrDefaultAsync(cancellationToken);
}
