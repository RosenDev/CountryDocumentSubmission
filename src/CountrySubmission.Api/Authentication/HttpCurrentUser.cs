using System.Security.Claims;
using CountrySubmission.Application.Abstractions;

namespace CountrySubmission.Api.Authentication;

public sealed class HttpCurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    public Guid Id => httpContextAccessor.HttpContext?.User.GetUserId()
        ?? throw new InvalidOperationException("The current request has no authenticated user.");
}

public static class ClaimsPrincipalExtensions
{
    public static Guid? GetUserId(this ClaimsPrincipal principal) =>
        Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var userId) ? userId : null;
}
