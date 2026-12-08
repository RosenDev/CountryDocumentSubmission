namespace CountrySubmission.Common.Infrastructure.Exceptions;

/// <summary>Error codes that do not belong to one application. They are part of the public API contract.</summary>
public static class ErrorCodes
{
    /// <summary>The problem details member that carries the code.</summary>
    public const string PropertyName = "code";

    public const string InvalidRequest = "invalid_request";
    public const string Unauthenticated = "unauthenticated";
    public const string Forbidden = "forbidden";
    public const string NotFound = "not_found";
    public const string MethodNotAllowed = "method_not_allowed";
    public const string ConcurrencyConflict = "concurrency_conflict";
    public const string RequestTooLarge = "request_too_large";
    public const string DocumentTooLarge = "document_too_large";
    public const string UnsupportedMediaType = "unsupported_media_type";
    public const string UnsupportedDocumentFormat = "unsupported_document_format";
    public const string InternalError = "internal_error";
    public const string Unknown = "error";
}
