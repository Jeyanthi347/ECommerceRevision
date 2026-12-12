
using System.Text.Json;
using ECommerceRevision_API.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;

namespace ECommerceRevision_Tests.IntegrationTests;

public class GlobalExceptionMiddlewareTests
{
    private readonly Mock<ILogger<GlobalExceptionMiddleware>>
        _loggerMock;

    public GlobalExceptionMiddlewareTests()
    {
        _loggerMock =
            new Mock<ILogger<GlobalExceptionMiddleware>>();
    }

    // 1. Normal request should continue to the next middleware.
    [Fact]
    public async Task InvokeAsync_WithoutException_CallsNextMiddleware()
    {
        bool nextCalled = false;

        var middleware = new GlobalExceptionMiddleware(
            context =>
            {
                nextCalled = true;
                return Task.CompletedTask;
            },
            _loggerMock.Object);

        var context = new DefaultHttpContext();

        await middleware.InvokeAsync(context);

        Assert.True(nextCalled);
        Assert.Equal(200, context.Response.StatusCode);
    }

    // 2. Unexpected exception should return HTTP 500.
    [Fact]
    public async Task InvokeAsync_WithException_ReturnsInternalServerError()
    {
        RequestDelegate next = context =>
            throw new InvalidOperationException("Test exception");

        var middleware = new GlobalExceptionMiddleware(
            next,
            _loggerMock.Object);

        var context = new DefaultHttpContext();
        context.Request.Method = "GET";
        context.Request.Path = "/api/test";

        await middleware.InvokeAsync(context);

        Assert.Equal(
            StatusCodes.Status500InternalServerError,
            context.Response.StatusCode);
    }

    // 3. Response should use ProblemDetails content type.
    [Fact]
    public async Task InvokeAsync_WithException_ReturnsProblemDetailsContentType()
    {
        RequestDelegate next = context =>
            throw new Exception("Unexpected error");

        var middleware = new GlobalExceptionMiddleware(
            next,
            _loggerMock.Object);

        var context = new DefaultHttpContext();

        await middleware.InvokeAsync(context);

        Assert.Equal(
            "application/problem+json",
            context.Response.ContentType);
    }

    // 4. ProblemDetails should contain correct response information.
    [Fact]
    public async Task InvokeAsync_WithException_ReturnsCorrectProblemDetails()
    {
        RequestDelegate next = context =>
            throw new Exception("Sensitive internal error");

        var middleware = new GlobalExceptionMiddleware(
            next,
            _loggerMock.Object);

        var context = new DefaultHttpContext();

        context.Request.Path = "/api/products";

        using var responseBody = new MemoryStream();

        context.Response.Body = responseBody;

        await middleware.InvokeAsync(context);

        responseBody.Position = 0;

        using var document =
            await JsonDocument.ParseAsync(responseBody);

        var root = document.RootElement;

        Assert.Equal(
            500,
            root.GetProperty("status").GetInt32());

        Assert.Equal(
            "Internal Server Error",
            root.GetProperty("title").GetString());

        Assert.Equal(
            "An unexpected server error occurred.",
            root.GetProperty("detail").GetString());

        Assert.Equal(
            "/api/products",
            root.GetProperty("instance").GetString());

        Assert.True(
            root.TryGetProperty("timestamp", out _));

        Assert.DoesNotContain(
            "Sensitive internal error",
            root.ToString());
    }

    // 5. Exception should be logged.
    [Fact]
    public async Task InvokeAsync_WithException_LogsError()
    {
        var exception =
            new InvalidOperationException("Database failure");

        RequestDelegate next = context =>
            throw exception;

        var middleware = new GlobalExceptionMiddleware(
            next,
            _loggerMock.Object);

        var context = new DefaultHttpContext();

        context.Request.Method = "POST";
        context.Request.Path = "/api/orders";

        await middleware.InvokeAsync(context);

        _loggerMock.Verify(
            logger => logger.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, type) =>
                    state.ToString()!.Contains(
                        "An unexpected error occurred")),
                exception,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }
}
