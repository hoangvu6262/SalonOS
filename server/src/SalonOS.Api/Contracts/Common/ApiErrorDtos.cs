namespace SalonOS.Api.Contracts.Common;

public sealed record ApiErrorResponseDto(bool Success, ApiErrorDto Error)
{
    public static ApiErrorResponseDto From(string code, string message, string traceId,
        IReadOnlyDictionary<string, string[]>? fieldErrors = null) =>
        new(false, new(code, message, fieldErrors, traceId));
}

public sealed record ApiErrorDto(
    string Code,
    string Message,
    IReadOnlyDictionary<string, string[]>? FieldErrors,
    string TraceId);
