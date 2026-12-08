namespace CountrySubmission.Common.Infrastructure.Exceptions;

public sealed class UnsupportedContentException(string message)
    : AppException(ErrorCodes.UnsupportedDocumentFormat, message);
