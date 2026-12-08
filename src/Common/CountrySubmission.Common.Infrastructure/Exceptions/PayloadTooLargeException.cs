namespace CountrySubmission.Common.Infrastructure.Exceptions;

/// <summary>The uploaded document is larger than allowed.</summary>
public sealed class PayloadTooLargeException(long maxSizeInBytes)
    : AppException(
        ErrorCodes.DocumentTooLarge,
        $"The document exceeds the maximum size of {maxSizeInBytes / (1024 * 1024)} MB.");
