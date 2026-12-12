
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceRevision_API.Middleware;

public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(
        RequestDelegate next,
        ILogger<GlobalExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            // Continue processing the HTTP request.
            await _next(context);
        }
        catch (Exception exception)
        {
            // Log the complete exception for developers.
            _logger.LogError(
                exception,
                "An unexpected error occurred while processing {Method} {Path}",
                context.Request.Method,
                context.Request.Path);

            // Return a safe ProblemDetails response.
            await HandleExceptionAsync(context);
        }
    }

    private static async Task HandleExceptionAsync(
        HttpContext context)
    {
        context.Response.Clear();

        context.Response.StatusCode =
            StatusCodes.Status500InternalServerError;

        context.Response.ContentType =
            "application/problem+json";

        var problemDetails = new ProblemDetails
        {
            Status = StatusCodes.Status500InternalServerError,
            Title = "Internal Server Error",
            Detail = "An unexpected server error occurred.",
            Instance = context.Request.Path
        };

        problemDetails.Extensions["timestamp"] =
            DateTime.UtcNow;

        // Serialize ProblemDetails into the HTTP response body.
        await JsonSerializer.SerializeAsync(
            context.Response.Body,
            problemDetails);
    }
}
