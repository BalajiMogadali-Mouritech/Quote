using QuoteClean.Domain.Exceptions;
using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Text.Json;
using ValidationException = QuoteClean.Domain.Exceptions.ValidationException;

namespace Quote.Server;

/// <summary>
/// Catches domain/application exceptions and maps them to appropriate HTTP responses.
/// Keeps controllers clean — no try/catch anywhere in controllers.
/// </summary>
public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next,
        ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next; _logger = logger;
    }

    public async Task InvokeAsync(HttpContext ctx)
    {
        try
        {
            await _next(ctx);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception: {Message}", ex.Message);
            await HandleExceptionAsync(ctx, ex);
        }
    }

    private static Task HandleExceptionAsync(HttpContext ctx, Exception ex)
    {
        var (status, title, errors) = ex switch
        {
            NotFoundException nfe =>
                (HttpStatusCode.NotFound, "Not Found",
                 new Dictionary<string, string[]> { ["detail"] = [nfe.Message] }),

            ConflictException ce =>
                (HttpStatusCode.Conflict, "Conflict",
                 new Dictionary<string, string[]> { ["detail"] = [ce.Message] }),

            ForbiddenException fe =>
                (HttpStatusCode.Forbidden, "Forbidden",
                 new Dictionary<string, string[]> { ["detail"] = [fe.Message] }),

            ValidationException ve =>
                (HttpStatusCode.UnprocessableEntity, "Validation Error", ve.Errors),

            DomainException de =>
                (HttpStatusCode.BadRequest, "Business Rule Violation",
                 new Dictionary<string, string[]> { ["detail"] = [de.Message] }),

            UnauthorizedAccessException ue =>
                (HttpStatusCode.Unauthorized, "Unauthorized",
                 new Dictionary<string, string[]> { ["detail"] = [ue.Message] }),

            _ =>
                (HttpStatusCode.InternalServerError, "Server Error",
                 new Dictionary<string, string[]>
                 {
                     ["detail"] = ["An unexpected error occurred. Please try again."]
                 })
        };

        var body = JsonSerializer.Serialize(new
        {
            type = $"https://httpstatuses.com/{(int)status}",
            title,
            status = (int)status,
            errors
        });

        ctx.Response.StatusCode = (int)status;
        ctx.Response.ContentType = "application/problem+json";
        return ctx.Response.WriteAsync(body);
    }
}

