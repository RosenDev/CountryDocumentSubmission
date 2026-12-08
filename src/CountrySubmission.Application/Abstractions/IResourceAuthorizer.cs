using CountrySubmission.Application.Common;

namespace CountrySubmission.Application.Abstractions;

/// <summary>
/// Asks whether the current user may perform an operation on a specific resource. The API implements it with
/// ASP.NET Core resource-based authorization, which keeps ASP.NET types out of this layer.
/// </summary>
public interface IResourceAuthorizer
{
    Task<bool> IsAllowedAsync(SubmissionResource submission, SubmissionOperation operation);

    Task<bool> IsAllowedAsync(CountryResource country, CountryOperation operation);
}
