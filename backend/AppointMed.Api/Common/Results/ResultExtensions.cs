using Microsoft.AspNetCore.WebUtilities;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace AppointMed.Api.Common.Results;

public static class ResultExtensions
{
    public static IResult ToHttpResult(this Result result) =>
        result.IsSuccess
            ? HttpResults.NoContent()
            : ToProblemResult(result.Error);

    public static IResult ToHttpResult<TValue>(this Result<TValue> result) =>
        result.IsSuccess
            ? HttpResults.Ok(result.Value)
            : ToProblemResult(result.Error);

    private static IResult ToProblemResult(Error error)
    {
        var statusCode = error.Type switch
        {
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorType.Failure => StatusCodes.Status500InternalServerError,
            _ => StatusCodes.Status500InternalServerError,
        };

        var detail = error.Type == ErrorType.Failure
            ? "An unexpected error occurred."
            : error.Message;

        var problemDetails = ProblemDetailsFactory.Create(
            statusCode,
            error.Code,
            ReasonPhrases.GetReasonPhrase(statusCode),
            detail,
            errors: error.Errors,
            extensions: error.Extensions);

        return HttpResults.Problem(problemDetails);
    }
}
