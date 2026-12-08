using CountrySubmission.Application.Common;
using Microsoft.AspNetCore.Authorization;

namespace CountrySubmission.Api.Authorization;

public sealed record SubmissionOperationRequirement(SubmissionOperation Operation) : IAuthorizationRequirement;

public sealed record CountryOperationRequirement(CountryOperation Operation) : IAuthorizationRequirement;
