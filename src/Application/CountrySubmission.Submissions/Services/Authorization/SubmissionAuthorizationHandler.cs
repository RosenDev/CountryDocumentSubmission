using CountrySubmission.Common.Infrastructure;
using CountrySubmission.Submissions.Domain;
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

        var requiredRole = RoleThroughRelation(userId, submission);

        if (requiredRole is { } role
            && IsPermitted(role, requirement.Operation)
            && await countries.FindRoleAsync(userId, submission.CountryId, role, CancellationToken.None) is not null)
        {
            context.Succeed(requirement);
        }
    }

    private static CountryRole? RoleThroughRelation(Guid userId, SubmissionResource submission)
    {
        if (userId == submission.EditorId)
        {
            return CountryRole.Editor;
        }

        return userId == submission.AssignedReviewerId ? CountryRole.Reviewer : null;
    }

    private static bool IsPermitted(CountryRole role, SubmissionOperation operation) => operation switch
    {
        SubmissionOperation.Read
            or SubmissionOperation.ReadSnapshots
            or SubmissionOperation.DownloadSnapshot
            or SubmissionOperation.ReadDecisionAttempts
            or SubmissionOperation.ReadAudit => true,

        SubmissionOperation.ReadDraftDocument
            or SubmissionOperation.UpdateDocument
            or SubmissionOperation.AssignReviewer
            or SubmissionOperation.Submit
            or SubmissionOperation.CompleteDistribution => role == CountryRole.Editor,

        SubmissionOperation.Approve
            or SubmissionOperation.Return => role == CountryRole.Reviewer,

        _ => false
    };
}
