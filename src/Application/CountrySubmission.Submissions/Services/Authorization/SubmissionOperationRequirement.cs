using Microsoft.AspNetCore.Authorization;

namespace CountrySubmission.Submissions.Services.Authorization;

internal sealed record SubmissionOperationRequirement(SubmissionOperation Operation) : IAuthorizationRequirement;
