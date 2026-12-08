using CountrySubmission.Common.Infrastructure.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace CountrySubmission.Common.Infrastructure.Middleware;

/// <summary>
/// The only place where exceptions become HTTP responses. Rule of thumb: 400 means the request is wrong by itself,
/// 409 means it is fine but the current state does not allow it.
/// </summary>
public sealed class ApiExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    private const string ProblemContentType = "application/problem+json";

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var problem = ToProblemDetails(exception);
        Log(exception, problem.Status);

        httpContext.Response.StatusCode = problem.Status!.Value;

        var isWritten = await problemDetailsService.TryWriteAsync(
            new ProblemDetailsContext { HttpContext = httpContext, ProblemDetails = problem });

        // A client asking only for a PDF does not accept JSON. The error is still more useful than an empty body.
        if (!isWritten)
        {
            await httpContext.Response.WriteAsJsonAsync(problem, options: null, ProblemContentType, cancellationToken);
        }

        return true;
    }

    private static ProblemDetails ToProblemDetails(Exception exception) => exception switch
    {
        AppException expected => new ProblemDetails
        {
            Status = GetStatusCode(expected),
            Detail = expected.Message,
            Extensions = { [ErrorCodes.PropertyName] = expected.Code }
        },

        BadHttpRequestException malformed => new ProblemDetails
        {
            Status = malformed.StatusCode,
            Detail = "The request could not be read."
        },

        _ => new ProblemDetails
        {
            Status = StatusCodes.Status500InternalServerError,
            Detail = "An unexpected error occurred.",
            Extensions = { [ErrorCodes.PropertyName] = ErrorCodes.InternalError }
        }
    };

    private static int GetStatusCode(AppException exception) => exception switch
    {
        InvalidInputException => StatusCodes.Status400BadRequest,
        AccessDeniedException => StatusCodes.Status403Forbidden,
        ResourceNotFoundException => StatusCodes.Status404NotFound,
        BusinessRuleViolationException or ConcurrencyConflictException => StatusCodes.Status409Conflict,
        PayloadTooLargeException => StatusCodes.Status413PayloadTooLarge,
        UnsupportedContentException => StatusCodes.Status415UnsupportedMediaType,
        _ => StatusCodes.Status500InternalServerError
    };

    private void Log(Exception exception, int? statusCode)
    {
        if (statusCode >= StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Unhandled exception");
        }
        else
        {
            logger.LogInformation("Request rejected with {StatusCode}: {Reason}", statusCode, exception.GetType().Name);
        }
    }
}
