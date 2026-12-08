namespace CountrySubmission.Common.Infrastructure.Exceptions;

public sealed class PayloadTooLargeException(long maxSizeInBytes)
    : AppException(
        ErrorCodes.DocumentTooLarge,
        $"The document exceeds the maximum size of {maxSizeInBytes / (1024 * 1024)} MB.");
