namespace SalonOS.Api.Contracts.Common;

public sealed record ApiErrorResponse(bool Success, ApiError Error)
{
    public static ApiErrorResponse From(string code, string message, string traceId,
        IReadOnlyDictionary<string, string[]>? fieldErrors = null) =>
        new(false, new(code, message, fieldErrors, traceId));
}

public sealed record ApiError(
    string Code,
    string Message,
    IReadOnlyDictionary<string, string[]>? FieldErrors,
    string TraceId);
