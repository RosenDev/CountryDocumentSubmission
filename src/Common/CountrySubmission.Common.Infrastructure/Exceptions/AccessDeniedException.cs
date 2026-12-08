namespace CountrySubmission.Common.Infrastructure.Exceptions;

/// <summary>The user is known, but may not perform this action on this resource.</summary>
public sealed class AccessDeniedException(string message = "You do not have permission to perform this action.")
    : AppException(ErrorCodes.Forbidden, message);
