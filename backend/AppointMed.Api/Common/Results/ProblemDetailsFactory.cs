using Microsoft.AspNetCore.Mvc;

namespace AppointMed.Api.Common.Results;

public static class ProblemDetailsFactory
{
    public const string CodeExtension = "code";
    public const string ErrorsExtension = "errors";

    public static ProblemDetails Create(
        int statusCode,
        string code,
        string title,
        string? detail,
        string? instance = null,
        IReadOnlyDictionary<string, string[]>? errors = null,
        IReadOnlyDictionary<string, object?>? extensions = null)
    {
        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = instance,
        };

        problemDetails.Extensions[CodeExtension] = code;

        if (errors is { Count: > 0 })
        {
            problemDetails.Extensions[ErrorsExtension] = errors.ToDictionary(
                pair => pair.Key,
                pair => pair.Value);
        }

        if (extensions is not null)
        {
            foreach (var extension in extensions)
            {
                problemDetails.Extensions[extension.Key] = extension.Value;
            }
        }

        return problemDetails;
    }
}
