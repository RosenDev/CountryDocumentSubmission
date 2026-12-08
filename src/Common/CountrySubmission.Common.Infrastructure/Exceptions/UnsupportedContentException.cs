namespace CountrySubmission.Common.Infrastructure.Exceptions;

/// <summary>The uploaded document is not in a supported format.</summary>
public sealed class UnsupportedContentException(string message)
    : AppException(ErrorCodes.UnsupportedDocumentFormat, message);
