using Microsoft.AspNetCore.Http;

namespace CountrySubmission.Common.Infrastructure.Exceptions;

public static class ErrorCodes
{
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

    public static string FromStatusCode(int? status) => status switch
    {
        StatusCodes.Status400BadRequest => InvalidRequest,
        StatusCodes.Status401Unauthorized => Unauthenticated,
        StatusCodes.Status403Forbidden => Forbidden,
        StatusCodes.Status404NotFound => NotFound,
        StatusCodes.Status405MethodNotAllowed => MethodNotAllowed,
        StatusCodes.Status413PayloadTooLarge => RequestTooLarge,
        StatusCodes.Status415UnsupportedMediaType => UnsupportedMediaType,
        _ => Unknown
    };
}
