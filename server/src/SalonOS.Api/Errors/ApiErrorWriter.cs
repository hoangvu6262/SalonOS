using SalonOS.Api.Contracts.Common;

namespace SalonOS.Api.Errors;

internal static class ApiErrorWriter
{
    internal static async Task WriteAsync(
        HttpContext context,
        int statusCode,
        string code,
        string message,
        IReadOnlyDictionary<string, string[]>? fieldErrors,
        CancellationToken cancellationToken)
    {
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(
            ApiErrorResponseDto.From(code, message, context.TraceIdentifier, fieldErrors),
            cancellationToken);
    }
}
