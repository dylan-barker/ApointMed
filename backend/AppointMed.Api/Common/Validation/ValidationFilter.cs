using FluentValidation;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace AppointMed.Api.Common.Validation;

public static class ValidationErrorCodes
{
    public const string ValidationFailed = "validation_failed";
}

public sealed class ValidationFilter<TRequest> : IEndpointFilter
    where TRequest : class
{
    public const string ValidationErrorCode = ValidationErrorCodes.ValidationFailed;

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var validator = context.HttpContext.RequestServices.GetService<IValidator<TRequest>>();
        if (validator is null)
        {
            return await next(context);
        }

        var request = context.Arguments.OfType<TRequest>().FirstOrDefault();
        if (request is null)
        {
            return await next(context);
        }

        var validationResult = await validator.ValidateAsync(request, context.HttpContext.RequestAborted);
        if (validationResult.IsValid)
        {
            return await next(context);
        }

        var errors = validationResult.Errors
            .GroupBy(failure => string.IsNullOrWhiteSpace(failure.PropertyName) ? "request" : failure.PropertyName)
            .ToDictionary(
                group => group.Key,
                group => group.Select(failure => failure.ErrorMessage).Distinct().ToArray());

        return HttpResults.ValidationProblem(
            errors,
            detail: "One or more validation errors occurred.",
            extensions: new Dictionary<string, object?>
            {
                [Common.Results.ProblemDetailsFactory.CodeExtension] = ValidationErrorCodes.ValidationFailed,
            });
    }
}
