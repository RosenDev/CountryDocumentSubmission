namespace CountrySubmission.Common.Infrastructure.Exceptions;

/// <summary>The resource does not exist, or the user must not learn that it does.</summary>
public sealed class ResourceNotFoundException(string resourceName)
    : AppException(ErrorCodes.NotFound, $"{resourceName} was not found.");
