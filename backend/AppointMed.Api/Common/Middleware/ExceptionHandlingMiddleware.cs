using AppointMed.Api.Common.Exceptions;
using AppointMed.Api.Common.Results;
using Microsoft.AspNetCore.WebUtilities;

namespace AppointMed.Api.Common.Middleware;

public sealed class ExceptionHandlingMiddleware
{
    public const string InternalErrorCode = "internal_error";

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
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            _logger.LogInformation("Request was cancelled by the client.");
        }
        catch (Exception exception)
        {
            await HandleExceptionAsync(context, exception);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var (statusCode, code, detail) = exception switch
        {
            AppException appException => (
                (int)appException.StatusCode,
                appException.Code,
                appException.Message),
            _ => (
                StatusCodes.Status500InternalServerError,
                InternalErrorCode,
                "An unexpected error occurred."),
        };

        if (statusCode >= StatusCodes.Status500InternalServerError)
        {
            _logger.LogError(
                exception,
                "Unhandled exception. ErrorCode: {ErrorCode}, CorrelationId: {CorrelationId}",
                code,
                CorrelationIdMiddleware.GetCorrelationId(context));
        }
        else
        {
            _logger.LogWarning(
                "Request failed with {StatusCode}. ErrorCode: {ErrorCode}, CorrelationId: {CorrelationId}",
                statusCode,
                code,
                CorrelationIdMiddleware.GetCorrelationId(context));
        }

        if (context.Response.HasStarted)
        {
            _logger.LogWarning("Response already started; cannot write ProblemDetails response.");
            return;
        }

        context.Response.Clear();
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/problem+json";
        context.Response.Headers[CorrelationIdMiddleware.HeaderName] =
            CorrelationIdMiddleware.GetCorrelationId(context);

        var problemDetails = ProblemDetailsFactory.Create(
            statusCode,
            code,
            ReasonPhrases.GetReasonPhrase(statusCode),
            detail,
            context.Request.Path);

        await context.Response.WriteAsJsonAsync(
            problemDetails,
            options: null,
            contentType: "application/problem+json",
            cancellationToken: context.RequestAborted);
    }
}
