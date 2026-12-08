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

        var role = userId == submission.AssignedReviewerId ? CountryRole.Reviewer : CountryRole.Editor;

        if (IsPermitted(role, requirement.Operation)
            && await countries.FindRoleAsync(userId, submission.CountryId, role, CancellationToken.None) is not null)
        {
            context.Succeed(requirement);
        }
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
            or SubmissionOperation.Withdraw
            or SubmissionOperation.CompleteDistribution => role == CountryRole.Editor,

        SubmissionOperation.Approve
            or SubmissionOperation.Return => role == CountryRole.Reviewer,

        _ => false
    };
}
