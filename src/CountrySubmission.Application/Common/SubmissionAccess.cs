using CountrySubmission.Application.Abstractions;
using CountrySubmission.Domain.Entities;

namespace CountrySubmission.Application.Common;

/// <summary>
/// The one place that turns an authorization decision into an outcome. Commands answer "forbidden"; reads hide
/// submissions the user cannot see behind "not found".
/// </summary>
public sealed class SubmissionAccess(ISubmissionReadStore readStore, IResourceAuthorizer authorizer)
{
    /// <summary>Unwraps the result of a repository load and checks that the current user may change it.</summary>
    public async Task<Submission> AuthorizeCommandAsync(Submission? submission, SubmissionOperation operation)
    {
        if (submission is null)
        {
            throw new ResourceNotFoundException("Submission");
        }

        return await authorizer.IsAllowedAsync(SubmissionResource.From(submission), operation)
            ? submission
            : throw new AccessDeniedException();
    }

    public async Task<SubmissionResource> AuthorizeReadAsync(
        Guid submissionId,
        SubmissionOperation operation,
        CancellationToken cancellationToken)
    {
        var resource = await readStore.FindResourceAsync(submissionId, cancellationToken);

        if (resource is null || !await authorizer.IsAllowedAsync(resource, SubmissionOperation.Read))
        {
            throw new ResourceNotFoundException("Submission");
        }

        // The user already knows the submission exists, so there is nothing left to hide.
        return await authorizer.IsAllowedAsync(resource, operation)
            ? resource
            : throw new AccessDeniedException();
    }

    public async Task AuthorizeCountryAsync(Guid countryId, CountryOperation operation)
    {
        if (!await authorizer.IsAllowedAsync(new CountryResource(countryId), operation))
        {
            throw new AccessDeniedException();
        }
    }
}
