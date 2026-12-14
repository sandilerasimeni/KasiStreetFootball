using KasiStreetFootball.Core.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KasiStreetFootball.Api.Middleware;

public sealed class ExceptionHandlingMiddleware(
    RequestDelegate next,
    ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception exception)
        {
            if (context.Response.HasStarted)
                throw;

            var (status, title) = exception switch
            {
                NotFoundException => (StatusCodes.Status404NotFound, "Resource not found"),
                ConflictException => (StatusCodes.Status409Conflict, "Request conflicts with current state"),
                ArgumentException => (StatusCodes.Status400BadRequest, "Invalid request"),
                DbUpdateException => (StatusCodes.Status409Conflict, "Request conflicts with existing data"),
                _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred")
            };

            if (status >= 500)
                logger.LogError(exception, "Unhandled error while processing {Path}", context.Request.Path);
            else
                logger.LogInformation(exception, "Request rejected at {Path}", context.Request.Path);

            context.Response.StatusCode = status;
            await context.Response.WriteAsJsonAsync(new ProblemDetails
            {
                Status = status,
                Title = title,
                Detail = status >= 500 ? "The request could not be completed." : exception.Message,
                Instance = context.Request.Path
            });
        }
    }
}
