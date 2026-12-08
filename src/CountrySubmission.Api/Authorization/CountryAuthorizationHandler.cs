using CountrySubmission.Api.Authentication;
using CountrySubmission.Application.Abstractions;
using CountrySubmission.Application.Common;
using CountrySubmission.Domain.Enums;
using Microsoft.AspNetCore.Authorization;

namespace CountrySubmission.Api.Authorization;

/// <summary>Creating submissions and choosing Reviewers or recipients are Editor tasks, per country.</summary>
public sealed class CountryAuthorizationHandler(ICountryDirectory directory)
    : AuthorizationHandler<CountryOperationRequirement, CountryResource>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        CountryOperationRequirement requirement,
        CountryResource country)
    {
        if (context.User.GetUserId() is { } userId
            && await directory.FindRoleAsync(userId, country.CountryId, CountryRole.Editor, CancellationToken.None) is not null)
        {
            context.Succeed(requirement);
        }
    }
}
