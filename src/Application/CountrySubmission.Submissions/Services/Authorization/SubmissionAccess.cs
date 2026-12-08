using CountrySubmission.Common.Infrastructure.Authentication;
using CountrySubmission.Common.Infrastructure.Exceptions;
using CountrySubmission.Submissions.Domain;
using CountrySubmission.Submissions.Infrastructure.Repositories;
using Microsoft.AspNetCore.Authorization;

namespace CountrySubmission.Submissions.Services.Authorization;

/// <summary>
/// The one place that turns an authorization decision into an outcome. Changes are answered with "forbidden"; reads
/// hide submissions the user cannot see behind "not found".
/// </summary>
internal sealed class SubmissionAccess(
    IAuthorizationService authorizationService,
    ISubmissionReadRepository submissions,
    ICountryRepository countries,
    ICurrentUser currentUser)
{
    public async Task EnsureCanChangeAsync(Submission submission, SubmissionOperation operation)
    {
        var resource = new SubmissionResource(
            submission.Id,
            submission.CountryId,
            submission.EditorId,
            submission.AssignedReviewerId);

        if (!await IsAllowedAsync(resource, operation))
        {
            throw new AccessDeniedException();
        }
    }

    public async Task EnsureCanReadAsync(
        Guid submissionId,
        SubmissionOperation operation,
        CancellationToken cancellationToken)
    {
        var resource = await submissions.FindResourceAsync(submissionId, cancellationToken);

        if (resource is null || !await IsAllowedAsync(resource, SubmissionOperation.Read))
        {
            throw new ResourceNotFoundException(nameof(Submission));
        }

        // The user already knows the submission exists, so there is nothing left to hide.
        if (!await IsAllowedAsync(resource, operation))
        {
            throw new AccessDeniedException();
        }
    }

    /// <summary>Creating submissions and choosing Reviewers or recipients are Editor tasks, per country.</summary>
    public async Task EnsureIsEditorAsync(Guid countryId, CancellationToken cancellationToken)
    {
        var role = await countries.FindRoleAsync(currentUser.Id, countryId, CountryRole.Editor, cancellationToken);

        if (role is null)
        {
            throw new AccessDeniedException();
        }
    }

    private async Task<bool> IsAllowedAsync(SubmissionResource resource, SubmissionOperation operation)
    {
        var result = await authorizationService.AuthorizeAsync(
            currentUser.Principal,
            resource,
            new SubmissionOperationRequirement(operation));

        return result.Succeeded;
    }
}
