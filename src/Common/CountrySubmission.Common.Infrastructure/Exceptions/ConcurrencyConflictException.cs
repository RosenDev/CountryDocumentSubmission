namespace CountrySubmission.Common.Infrastructure.Exceptions;

public sealed class ConcurrencyConflictException(Exception innerException)
    : AppException(
        ErrorCodes.ConcurrencyConflict,
        "The resource was changed by another request. Reload it and try again.",
        innerException);
