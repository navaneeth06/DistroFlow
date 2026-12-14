using DistroFlow.Application.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace DistroFlow.Api.Extensions;

public static class ResultExtensions
{
    public static IActionResult ToActionResult<T>(this ControllerBase controller, Result<T> result) =>
        result.IsSuccess ? controller.Ok(result.Value) : controller.ToProblem(result.Error!);

    public static IActionResult ToCreatedResult<T>(this ControllerBase controller, Result<T> result) =>
        result.IsSuccess
            ? controller.StatusCode(StatusCodes.Status201Created, result.Value)
            : controller.ToProblem(result.Error!);

    public static IActionResult ToActionResult(this ControllerBase controller, Result result) =>
        result.IsSuccess ? controller.NoContent() : controller.ToProblem(result.Error!);

    // 202: the work was accepted and finishes in the background.
    public static IActionResult ToAcceptedResult(this ControllerBase controller, Result result) =>
        result.IsSuccess ? controller.Accepted() : controller.ToProblem(result.Error!);

    private static IActionResult ToProblem(this ControllerBase controller, Error error)
    {
        if (error.FieldErrors is not null)
        {
            var modelState = new ModelStateDictionary();
            foreach (var (field, messages) in error.FieldErrors)
            {
                foreach (var message in messages)
                    modelState.AddModelError(field, message);
            }

            return controller.ValidationProblem(modelState);
        }

        var statusCode = error.Type switch
        {
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            _ => throw new ArgumentOutOfRangeException(nameof(error), error.Type, "Unknown error type.")
        };

        return controller.Problem(detail: error.Message, statusCode: statusCode);
    }
}
