using CountrySubmission.Common.Infrastructure.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc.Filters;

namespace CountrySubmission.Common.Infrastructure.Filters;

/// <summary>
/// Stops oversized uploads before they are buffered, and reads the form itself. Without this, MVC model binding
/// swallows the server's "body too large" error and reports a generic 400 instead of 413.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class UploadSizeLimitAttribute(long maxFileSizeInBytes) : Attribute, IAsyncResourceFilter
{
    /// <summary>Room for multipart headers. The exact file size is checked once the form has been read.</summary>
    private const long FormOverheadInBytes = 64 * 1024;

    private readonly long _maxRequestSize = maxFileSizeInBytes + FormOverheadInBytes;

    public async Task OnResourceExecutionAsync(ResourceExecutingContext context, ResourceExecutionDelegate next)
    {
        var httpContext = context.HttpContext;

        if (httpContext.Request.ContentLength > _maxRequestSize)
        {
            throw new PayloadTooLargeException(maxFileSizeInBytes);
        }

        // Covers chunked requests, which announce no length.
        if (httpContext.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } bodySize)
        {
            bodySize.MaxRequestBodySize = _maxRequestSize;
        }

        try
        {
            // Model binding reuses this parsed form.
            await httpContext.Request.ReadFormAsync(httpContext.RequestAborted);
        }
        catch (BadHttpRequestException exception) when (exception.StatusCode == StatusCodes.Status413PayloadTooLarge)
        {
            throw new PayloadTooLargeException(maxFileSizeInBytes);
        }
        catch (Exception exception) when (IsMalformedForm(exception))
        {
            throw new BadHttpRequestException("Malformed or truncated multipart form.", exception);
        }

        await next();
    }

    /// <summary>A bad boundary or header, or a body that ends too early.</summary>
    private static bool IsMalformedForm(Exception exception) =>
        exception is InvalidDataException or (IOException and not BadHttpRequestException);
}
