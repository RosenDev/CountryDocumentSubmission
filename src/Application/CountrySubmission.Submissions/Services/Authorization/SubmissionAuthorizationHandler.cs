using CountrySubmission.Common.Infrastructure;
using CountrySubmission.Submissions.Infrastructure.Repositories;
using Microsoft.AspNetCore.Authorization;

namespace CountrySubmission.Submissions.Services.Authorization;

internal sealed class SubmissionAuthorizationHandler(ICountryRepository countries)
    : AuthorizationHandler<SubmissionOperationRequirement, SubmissionResource>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        SubmissionOperationRequirement requirement,
        SubmissionResource submission)
    {
        if (context.User.GetUserId() is not { } userId)
        {
            return;
        }

        var role = SubmissionPermissions.GetRole(userId, submission.AssignedReviewerId);

        if (SubmissionPermissions.IsPermitted(role, requirement.Operation)
            && await countries.FindRoleAsync(userId, submission.CountryId, role, CancellationToken.None) is not null)
        {
            context.Succeed(requirement);
        }
    }
}
