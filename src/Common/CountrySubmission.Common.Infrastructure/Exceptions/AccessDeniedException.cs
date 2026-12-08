namespace CountrySubmission.Common.Infrastructure.Exceptions;

public sealed class AccessDeniedException(string message = "You do not have permission to perform this action.")
    : AppException(ErrorCodes.Forbidden, message);
