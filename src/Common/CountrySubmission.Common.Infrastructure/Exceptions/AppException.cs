namespace CountrySubmission.Common.Infrastructure.Exceptions;

/// <summary>
/// Base for every expected failure. The message is safe to show to API clients. An application may derive its own
/// exceptions from the types in this folder; the shared error handler then maps them without knowing them.
/// </summary>
public abstract class AppException(string code, string message, Exception? innerException = null)
    : Exception(message, innerException)
{
    public string Code { get; } = code;
}
