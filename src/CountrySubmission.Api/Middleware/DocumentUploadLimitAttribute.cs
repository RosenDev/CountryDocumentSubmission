using CountrySubmission.Domain.Exceptions;
using CountrySubmission.Domain.ValueObjects;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc.Filters;

namespace CountrySubmission.Api.Middleware;

/// <summary>
/// Stops oversized uploads before they are buffered, and reads the form itself. Without this, MVC model binding
/// swallows the server's "body too large" error and reports a generic 400 instead of 413.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class DocumentUploadLimitAttribute : Attribute, IAsyncResourceFilter
{
    /// <summary>Room for multipart boundaries and headers. The exact document limit is enforced by the domain.</summary>
    private const long MaxRequestSize = DocumentFile.MaxSizeInBytes + (64 * 1024);

    public async Task OnResourceExecutionAsync(ResourceExecutingContext context, ResourceExecutionDelegate next)
    {
        var httpContext = context.HttpContext;

        if (httpContext.Request.ContentLength > MaxRequestSize)
        {
            throw new DocumentTooLargeException(DocumentFile.MaxSizeInBytes);
        }

        // Covers chunked requests, which announce no length.
        if (httpContext.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } bodySize)
        {
            bodySize.MaxRequestBodySize = MaxRequestSize;
        }

        try
        {
            // Model binding reuses this parsed form.
            await httpContext.Request.ReadFormAsync(httpContext.RequestAborted);
        }
        catch (BadHttpRequestException exception) when (exception.StatusCode == StatusCodes.Status413PayloadTooLarge)
        {
            throw new DocumentTooLargeException(DocumentFile.MaxSizeInBytes);
        }
        catch (Exception exception) when (exception is InvalidDataException or (IOException and not BadHttpRequestException))
        {
            throw new BadHttpRequestException("Malformed or truncated multipart form.", exception);
        }

        await next();
    }
}
