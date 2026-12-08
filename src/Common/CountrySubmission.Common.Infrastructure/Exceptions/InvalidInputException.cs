namespace CountrySubmission.Common.Infrastructure.Exceptions;

/// <summary>The supplied value is wrong by itself, whatever the state of the system.</summary>
public class InvalidInputException(string code, string message) : AppException(code, message);
