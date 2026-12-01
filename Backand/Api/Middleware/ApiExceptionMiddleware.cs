using Application.Common;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Api.Middleware;

public sealed class ApiExceptionMiddleware(RequestDelegate next, ILogger<ApiExceptionMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try { await next(context); }
        catch (Exception ex)
        {
            var (status, title) = ex switch { ValidationException => (400, "Validation failed"), NotFoundException => (404, "Not found"), ConflictException or DbUpdateConcurrencyException => (409, "Conflict"), ForbiddenException => (403, "Forbidden"), _ => (500, "Unexpected server error") };
            if (status == 500) logger.LogError(ex, "Unhandled API exception. CorrelationId={CorrelationId}", context.TraceIdentifier); else logger.LogWarning(ex, "API request rejected. CorrelationId={CorrelationId}", context.TraceIdentifier);
            context.Response.StatusCode = status; context.Response.ContentType = "application/problem+json";
            var problem = new ProblemDetails { Status = status, Title = title, Detail = status == 500 ? "An unexpected error occurred." : ex.Message, Instance = context.Request.Path };
            problem.Extensions["correlationId"] = context.TraceIdentifier;
            if (ex is ValidationException validation) problem.Extensions["errors"] = validation.Errors.GroupBy(x => x.PropertyName).ToDictionary(x => x.Key, x => x.Select(e => e.ErrorMessage).ToArray());
            await context.Response.WriteAsJsonAsync(problem);
        }
    }
}
