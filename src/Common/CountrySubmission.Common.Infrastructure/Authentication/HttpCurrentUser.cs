using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace CountrySubmission.Common.Infrastructure.Authentication;

internal sealed class HttpCurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    public Guid Id => Principal.GetUserId()
        ?? throw new InvalidOperationException("The current request has no authenticated user.");

    public ClaimsPrincipal Principal => httpContextAccessor.HttpContext?.User
        ?? throw new InvalidOperationException("There is no active HTTP request.");
}
