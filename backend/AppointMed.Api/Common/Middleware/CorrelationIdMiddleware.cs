using Microsoft.Extensions.Primitives;
using Serilog.Context;

namespace AppointMed.Api.Common.Middleware;

public sealed class CorrelationIdMiddleware
{
    public const string HeaderName = "X-Correlation-Id";

    private const string ItemKey = "CorrelationId";
    private const int MaxLength = 64;
    private readonly RequestDelegate _next;

    public CorrelationIdMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = ResolveCorrelationId(context.Request.Headers[HeaderName]);
        context.Items[ItemKey] = correlationId;
        context.Response.Headers[HeaderName] = correlationId;

        using (LogContext.PushProperty("CorrelationId", correlationId))
        {
            await _next(context);
        }
    }

    public static string GetCorrelationId(HttpContext context) =>
        context.Items.TryGetValue(ItemKey, out var value) && value is string correlationId
            ? correlationId
            : context.TraceIdentifier;

    private static string ResolveCorrelationId(StringValues headerValues)
    {
        var candidate = headerValues.ToString();
        if (candidate.Length is > 0 and <= MaxLength && candidate.All(IsAllowedCharacter))
        {
            return candidate;
        }

        return Guid.NewGuid().ToString("N");
    }

    private static bool IsAllowedCharacter(char character) =>
        char.IsLetterOrDigit(character) || character is '-' or '_' or '.';
}
