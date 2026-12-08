namespace CountrySubmission.Common.Infrastructure.Exceptions;

public class BusinessRuleViolationException(string code, string message) : AppException(code, message);
