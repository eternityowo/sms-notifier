using ErrorOr;
using Microsoft.AspNetCore.Http.HttpResults;

namespace SmsNotifier.Api.Api;

public static class ErrorExtensions
{
    public static ProblemHttpResult ToProblem(this Error error) => new List<Error> { error }.ToProblem();

    public static ProblemHttpResult ToProblem(this List<Error> errors)
    {
        var first = errors[0];
        var status = first.Type switch
        {
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            ErrorType.Failure => StatusCodes.Status422UnprocessableEntity,
            _ => StatusCodes.Status500InternalServerError,
        };

        return TypedResults.Problem(
            statusCode: status,
            detail: first.Description,
            extensions: new Dictionary<string, object?>
            {
                ["errors"] = errors.Select(e => new { e.Code, e.Description }).ToList(),
            });
    }
}
