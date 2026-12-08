using CountrySubmission.Application.Common;
using CountrySubmission.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace CountrySubmission.Api.Middleware;

/// <summary>
/// The only place where exceptions become HTTP responses. Rule of thumb: 400 means the request is wrong by itself,
/// 409 means it is fine but the current state does not allow it.
/// </summary>
public sealed class ApiExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (status, code, detail) = Map(exception);

        if (status >= StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Unhandled exception");
        }
        else
        {
            logger.LogInformation("Request rejected with {StatusCode} {ErrorCode}", status, code);
        }

        var problem = new ProblemDetails { Status = status, Detail = detail };
        if (code is not null)
        {
            problem.Extensions[ProblemDetailsSetup.CodeKey] = code;
        }

        httpContext.Response.StatusCode = status;

        var written = await problemDetailsService.TryWriteAsync(
            new ProblemDetailsContext { HttpContext = httpContext, ProblemDetails = problem });

        // A client asking only for a PDF does not accept JSON. The error is still more useful than an empty body.
        if (!written)
        {
            await httpContext.Response.WriteAsJsonAsync(
                problem,
                options: null,
                contentType: "application/problem+json",
                cancellationToken);
        }

        return true;
    }

    private static (int Status, string? Code, string Detail) Map(Exception exception) => exception switch
    {
        DomainValidationException e => (StatusCodes.Status400BadRequest, e.Code, e.Message),
        ActorNotPermittedException e => (StatusCodes.Status403Forbidden, e.Code, e.Message),
        DocumentTooLargeException e => (StatusCodes.Status413PayloadTooLarge, e.Code, e.Message),
        UnsupportedDocumentFormatException e => (StatusCodes.Status415UnsupportedMediaType, e.Code, e.Message),
        BusinessRuleViolationException e => (StatusCodes.Status409Conflict, e.Code, e.Message),

        AccessDeniedException e => (StatusCodes.Status403Forbidden, "forbidden", e.Message),
        ResourceNotFoundException e => (StatusCodes.Status404NotFound, "not_found", e.Message),
        ConcurrencyConflictException e => (StatusCodes.Status409Conflict, "concurrency_conflict", e.Message),

        BadHttpRequestException e => (e.StatusCode, null, "The request could not be read."),

        _ => (StatusCodes.Status500InternalServerError, "internal_error", "An unexpected error occurred.")
    };
}
