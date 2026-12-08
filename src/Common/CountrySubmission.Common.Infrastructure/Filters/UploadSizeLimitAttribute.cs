using CountrySubmission.Common.Infrastructure.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc.Filters;

namespace CountrySubmission.Common.Infrastructure.Filters;

[AttributeUsage(AttributeTargets.Method)]
public sealed class UploadSizeLimitAttribute(long maxFileSizeInBytes) : Attribute, IAsyncResourceFilter
{
    private const long FormOverheadInBytes = 64 * 1024;

    private readonly long _maxRequestSize = maxFileSizeInBytes + FormOverheadInBytes;

    public async Task OnResourceExecutionAsync(ResourceExecutingContext context, ResourceExecutionDelegate next)
    {
        var httpContext = context.HttpContext;

        if (!httpContext.Request.HasFormContentType)
        {
            await next();
            return;
        }

        if (httpContext.Request.ContentLength > _maxRequestSize)
        {
            throw new PayloadTooLargeException(maxFileSizeInBytes);
        }

        if (httpContext.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } bodySize)
        {
            bodySize.MaxRequestBodySize = _maxRequestSize;
        }

        try
        {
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

    private static bool IsMalformedForm(Exception exception) =>
        exception is InvalidDataException or (IOException and not BadHttpRequestException);
}
