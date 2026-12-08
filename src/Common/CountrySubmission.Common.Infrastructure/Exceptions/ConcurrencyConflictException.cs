namespace CountrySubmission.Common.Infrastructure.Exceptions;

/// <summary>The resource changed between being read and being saved. Nothing was committed.</summary>
public sealed class ConcurrencyConflictException(Exception innerException)
    : AppException(
        ErrorCodes.ConcurrencyConflict,
        "The resource was changed by another request. Reload it and try again.",
        innerException);
