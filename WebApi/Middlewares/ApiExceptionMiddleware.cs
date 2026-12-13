using Application;
using Microsoft.EntityFrameworkCore;

namespace WebApi.Middlewares;

public class ApiExceptionMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (ApiException exception)
        {
            context.Response.StatusCode = exception.StatusCode;
            await Results.Problem(
                statusCode: exception.StatusCode,
                title: exception.Message).ExecuteAsync(context);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Another request changed the same row (optimistic concurrency via xmin).
            await Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "The resource was modified by another request. Reload it and try again.").ExecuteAsync(context);
        }
    }
}
