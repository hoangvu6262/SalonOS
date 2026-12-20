using Microsoft.AspNetCore.Mvc;
using SalonOS.Api.Contracts.Common;
using SalonOS.Application.Common;

namespace SalonOS.Api.Errors;

internal static class OperationResultExtensions
{
    internal static ActionResult<ApiResponseDto<T>> ToActionResult<T>(
        this ControllerBase controller,
        OperationResult<T> result)
    {
        if (result.Error is null)
            return controller.Ok(ApiResponseDto<T>.From(result.Value!));

        var statusCode = result.Error.Kind switch
        {
            ErrorKind.Validation => StatusCodes.Status400BadRequest,
            ErrorKind.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorKind.Forbidden => StatusCodes.Status403Forbidden,
            ErrorKind.NotFound => StatusCodes.Status404NotFound,
            ErrorKind.Conflict => StatusCodes.Status409Conflict,
            ErrorKind.Unavailable => StatusCodes.Status503ServiceUnavailable,
            _ => StatusCodes.Status500InternalServerError
        };
        return new ObjectResult(ApiErrorResponseDto.From(result.Error.Code, result.Error.Message,
            controller.HttpContext.TraceIdentifier, result.Error.FieldErrors))
        {
            StatusCode = statusCode
        };
    }
}
