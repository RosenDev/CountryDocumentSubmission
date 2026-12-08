using CountrySubmission.Api.Authentication;
using CountrySubmission.Application.Abstractions;
using CountrySubmission.Application.Common;
using CountrySubmission.Domain.Enums;
using Microsoft.AspNetCore.Authorization;

namespace CountrySubmission.Api.Authorization;

/// <summary>
/// Access needs two things at once: the right relation to this submission (its Editor, or its assigned Reviewer) and
/// the matching role in its country, looked up now. A role alone, or a relation alone, grants nothing.
/// Whether the workflow allows the action at this moment is a separate question, answered by the domain.
/// </summary>
public sealed class SubmissionAuthorizationHandler(ICountryDirectory directory)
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
            && await directory.FindRoleAsync(userId, submission.CountryId, role, CancellationToken.None) is not null)
        {
            context.Succeed(requirement);
        }
    }

    /// <summary>Ownership is checked first, so an owner can never act as the Reviewer of their own submission.</summary>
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
