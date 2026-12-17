namespace SalonOS.Application.Common;

public enum ErrorKind
{
    Validation,
    Unauthorized,
    Forbidden,
    NotFound,
    Conflict,
    Unavailable
}

public sealed class DependencyUnavailableException(string message, Exception? innerException = null)
    : Exception(message, innerException);

public sealed record ApplicationError(
    string Code,
    string Message,
    ErrorKind Kind,
    IReadOnlyDictionary<string, string[]>? FieldErrors = null);

public sealed record OperationResult<T>(T? Value, ApplicationError? Error)
{
    public bool IsSuccess => Error is null;

    public static OperationResult<T> Success(T value) => new(value, null);

    public static OperationResult<T> Failure(ApplicationError error) => new(default, error);

    public OperationResult<TResult> Map<TResult>(Func<T, TResult> mapper) => Error is null
        ? OperationResult<TResult>.Success(mapper(Value!))
        : OperationResult<TResult>.Failure(Error);
}
