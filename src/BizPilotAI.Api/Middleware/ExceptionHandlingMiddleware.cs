using System.Net;
using System.Text.Json;
using BizPilotAI.Contracts.Responses;
using BizPilotAI.Domain.Exceptions;

namespace BizPilotAI.Api.Middleware;

public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleAsync(context, ex);
        }
    }

    private async Task HandleAsync(HttpContext context, Exception ex)
    {
        var (statusCode, error) = ex switch
        {
            NotFoundException nf => (HttpStatusCode.NotFound, new ApiErrorResponse(nf.Code, nf.Message)),
            ForbiddenException fb => (HttpStatusCode.Forbidden, new ApiErrorResponse(fb.Code, fb.Message)),
            ConflictException cf => (HttpStatusCode.Conflict, new ApiErrorResponse(cf.Code, cf.Message)),
            ValidationException ve => (HttpStatusCode.BadRequest, new ApiErrorResponse(ve.Code, ve.Message, ve.Errors)),
            DomainException de => (HttpStatusCode.BadRequest, new ApiErrorResponse(de.Code, de.Message)),
            _ => (HttpStatusCode.InternalServerError, new ApiErrorResponse("INTERNAL_ERROR", "An unexpected error occurred."))
        };

        if (statusCode == HttpStatusCode.InternalServerError)
        {
            _logger.LogError(ex, "Unhandled exception on {Method} {Path}", context.Request.Method, context.Request.Path);
        }

        context.Response.StatusCode = (int)statusCode;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsync(JsonSerializer.Serialize(error, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        }));
    }
}
