namespace CountrySubmission.Common.Infrastructure.Exceptions;

public sealed class ResourceNotFoundException(string resourceName)
    : AppException(ErrorCodes.NotFound, $"{resourceName} was not found.");
