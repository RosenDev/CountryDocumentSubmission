using CountrySubmission.Application.Abstractions;
using CountrySubmission.Application.Common;
using Microsoft.AspNetCore.Authorization;

namespace CountrySubmission.Api.Authorization;

/// <summary>Connects the Application layer to ASP.NET Core's <see cref="IAuthorizationService"/>.</summary>
public sealed class ResourceAuthorizer(
    IAuthorizationService authorizationService,
    IHttpContextAccessor httpContextAccessor) : IResourceAuthorizer
{
    public Task<bool> IsAllowedAsync(SubmissionResource submission, SubmissionOperation operation) =>
        AuthorizeAsync(submission, new SubmissionOperationRequirement(operation));

    public Task<bool> IsAllowedAsync(CountryResource country, CountryOperation operation) =>
        AuthorizeAsync(country, new CountryOperationRequirement(operation));

    private async Task<bool> AuthorizeAsync(object resource, IAuthorizationRequirement requirement)
    {
        var user = httpContextAccessor.HttpContext?.User
            ?? throw new InvalidOperationException("Authorization requires an active HTTP request.");

        return (await authorizationService.AuthorizeAsync(user, resource, requirement)).Succeeded;
    }
}
