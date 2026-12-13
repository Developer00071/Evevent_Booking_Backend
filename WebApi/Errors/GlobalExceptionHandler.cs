using Application.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace WebApi.Errors;

/// <summary>
/// Converts every exception into an RFC 9457 ProblemDetails response.
/// Business errors keep their message; unexpected errors are logged with the full exception
/// and the client only receives a generic message with a traceId (no stack trace).
/// </summary>
public sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    private const int ClientClosedRequest = 499;

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (status, title, detail) = Map(exception, httpContext);

        if (status == ClientClosedRequest)
        {
            logger.LogDebug("Request {Method} {Path} was cancelled by the client.", httpContext.Request.Method, httpContext.Request.Path);
            httpContext.Response.StatusCode = status;
            return true;
        }

        if (status >= StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Unhandled exception while processing {Method} {Path}",
                httpContext.Request.Method, httpContext.Request.Path);
        }
        else if (exception is not AppException)
        {
            logger.LogWarning("Request {Method} {Path} failed with {StatusCode}: {Reason}",
                httpContext.Request.Method, httpContext.Request.Path, status, detail);
        }

        httpContext.Response.StatusCode = status;
        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = new ProblemDetails
            {
                Status = status,
                Title = title,
                Detail = detail,
                Type = $"https://httpstatuses.io/{status}"
            }
        });
    }

    private static (int Status, string Title, string Detail) Map(Exception exception, HttpContext httpContext) => exception switch
    {
        NotFoundException => (StatusCodes.Status404NotFound, "Not Found", exception.Message),
        ConflictException => (StatusCodes.Status409Conflict, "Conflict", exception.Message),
        BadRequestException => (StatusCodes.Status400BadRequest, "Bad Request", exception.Message),
        UnauthorizedException => (StatusCodes.Status401Unauthorized, "Unauthorized", exception.Message),
        ForbiddenException => (StatusCodes.Status403Forbidden, "Forbidden", exception.Message),

        DbUpdateConcurrencyException => (StatusCodes.Status409Conflict, "Conflict",
            "The resource was modified by another request. Reload it and try again."),
        DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } } =>
            (StatusCodes.Status409Conflict, "Conflict", "A record with the same unique value already exists."),
        DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation } } =>
            (StatusCodes.Status409Conflict, "Conflict", "The operation conflicts with related data."),
        DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.CheckViolation } } =>
            (StatusCodes.Status400BadRequest, "Bad Request", "The data violates a business constraint."),

        BadHttpRequestException badRequest => (badRequest.StatusCode, "Bad Request", "The request is malformed."),
        OperationCanceledException when httpContext.RequestAborted.IsCancellationRequested =>
            (ClientClosedRequest, "Client Closed Request", string.Empty),

        _ => (StatusCodes.Status500InternalServerError, "Internal Server Error",
            "An unexpected error occurred. Use the traceId when contacting support.")
    };
}
