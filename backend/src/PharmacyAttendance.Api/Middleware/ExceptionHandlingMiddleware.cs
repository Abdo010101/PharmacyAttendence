using System.Net;
using System.Text.Json;
using PharmacyAttendance.Domain.Exceptions;

namespace PharmacyAttendance.Api.Middleware;

public sealed class ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled exception processing {Method} {Path}", context.Request.Method, context.Request.Path);
            await WriteErrorAsync(context, ex);
        }
    }

    private static async Task WriteErrorAsync(HttpContext context, Exception exception)
    {
        var (status, code, message) = exception switch
        {
            DomainException domain => (HttpStatusCode.BadRequest, domain.Code, domain.Message),
            UnauthorizedAccessException => (HttpStatusCode.Unauthorized, "UNAUTHORIZED", "Unauthorized."),
            KeyNotFoundException => (HttpStatusCode.NotFound, "NOT_FOUND", "Not found."),
            _ => (HttpStatusCode.InternalServerError, "SERVER_ERROR", "Something went wrong. Please try again shortly.")
        };

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)status;

        var payload = new
        {
            error = new
            {
                code,
                message,
                details = new { }
            }
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(payload));
    }
}
