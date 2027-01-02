using System.Text.Json.Nodes;
using AppointMed.Api.Common.Exceptions;
using AppointMed.Api.Common.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AppointMed.Tests.Unit;

public class ExceptionHandlingMiddlewareTests
{
    [Fact]
    public async Task InvokeAsync_WhenUnhandledException_ReturnsGenericProblemDetails()
    {
        var context = CreateContext("/boom");
        var middleware = new ExceptionHandlingMiddleware(
            _ => throw new InvalidOperationException("sensitive internal detail"),
            NullLogger<ExceptionHandlingMiddleware>.Instance);

        await middleware.InvokeAsync(context);

        Assert.Equal(StatusCodes.Status500InternalServerError, context.Response.StatusCode);
        Assert.Equal("application/problem+json", context.Response.ContentType);
        var body = await ReadBodyAsync(context);
        Assert.Equal("internal_error", body["code"]?.GetValue<string>());
        Assert.Equal("An unexpected error occurred.", body["detail"]?.GetValue<string>());
        Assert.DoesNotContain("sensitive internal detail", body.ToJsonString());
    }

    [Fact]
    public async Task InvokeAsync_WhenAppException_ReturnsItsStatusCodeAndCode()
    {
        var context = CreateContext("/api/bookings/1");
        var middleware = new ExceptionHandlingMiddleware(
            _ => throw new NotFoundException("booking_not_found", "Booking was not found."),
            NullLogger<ExceptionHandlingMiddleware>.Instance);

        await middleware.InvokeAsync(context);

        Assert.Equal(StatusCodes.Status404NotFound, context.Response.StatusCode);
        var body = await ReadBodyAsync(context);
        Assert.Equal("booking_not_found", body["code"]?.GetValue<string>());
        Assert.Equal("Booking was not found.", body["detail"]?.GetValue<string>());
    }

    private static DefaultHttpContext CreateContext(string path)
    {
        var context = new DefaultHttpContext();
        context.Request.Path = path;
        context.Response.Body = new MemoryStream();
        return context;
    }

    private static async Task<JsonNode> ReadBodyAsync(HttpContext context)
    {
        context.Response.Body.Seek(0, SeekOrigin.Begin);
        using var reader = new StreamReader(context.Response.Body);
        var json = await reader.ReadToEndAsync();
        return JsonNode.Parse(json) ?? throw new InvalidOperationException("Response body was empty.");
    }
}
