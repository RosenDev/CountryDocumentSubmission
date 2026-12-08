namespace CountrySubmission.Domain.Exceptions;

/// <summary>Base for every rule violation raised by the domain. Messages are safe to show to API clients.</summary>
public abstract class DomainException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}

/// <summary>The supplied value is invalid on its own, whatever the state of the submission.</summary>
public sealed class DomainValidationException(string code, string message) : DomainException(code, message);

/// <summary>The request is well-formed, but the current business state does not allow it.</summary>
public class BusinessRuleViolationException(string code, string message) : DomainException(code, message);

/// <summary>The actor is not the person this submission allows to perform the action.</summary>
public sealed class ActorNotPermittedException(string message)
    : DomainException(DomainErrorCodes.Forbidden, message);

public sealed class DocumentTooLargeException(long maxSizeInBytes)
    : DomainException(
        DomainErrorCodes.DocumentTooLarge,
        $"The document exceeds the maximum size of {maxSizeInBytes / (1024 * 1024)} MB.");

public sealed class UnsupportedDocumentFormatException(string message)
    : DomainException(DomainErrorCodes.UnsupportedDocumentFormat, message);
