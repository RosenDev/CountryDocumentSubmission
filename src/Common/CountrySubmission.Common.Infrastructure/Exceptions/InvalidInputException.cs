namespace CountrySubmission.Common.Infrastructure.Exceptions;

public class InvalidInputException(string code, string message) : AppException(code, message);
