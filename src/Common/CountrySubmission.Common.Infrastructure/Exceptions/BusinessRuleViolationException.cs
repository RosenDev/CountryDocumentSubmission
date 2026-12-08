namespace CountrySubmission.Common.Infrastructure.Exceptions;

/// <summary>The request is well-formed, but the current business state does not allow it.</summary>
public class BusinessRuleViolationException(string code, string message) : AppException(code, message);
