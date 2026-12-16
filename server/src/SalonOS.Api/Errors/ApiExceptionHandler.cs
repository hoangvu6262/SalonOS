using Microsoft.AspNetCore.Diagnostics;
using SalonOS.Application.Common;

namespace SalonOS.Api.Errors;

internal sealed class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is OperationCanceledException && context.RequestAborted.IsCancellationRequested)
            return false;

        var unavailable = exception is DependencyUnavailableException;
        logger.Log(unavailable ? LogLevel.Warning : LogLevel.Error, exception,
            "API exception {TraceId}", context.TraceIdentifier);
        await ApiErrorWriter.WriteAsync(
            context,
            unavailable ? StatusCodes.Status503ServiceUnavailable : StatusCodes.Status500InternalServerError,
            unavailable ? "dependency.unavailable" : "server.unexpected",
            unavailable ? "A required service is temporarily unavailable." : "An unexpected error occurred.",
            null,
            cancellationToken);
        return true;
    }
}
