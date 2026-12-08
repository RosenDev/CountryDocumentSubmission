using System.Security.Claims;

namespace CountrySubmission.Common.Infrastructure.Authentication;

public interface ICurrentUser
{
    Guid Id { get; }

    ClaimsPrincipal Principal { get; }
}
