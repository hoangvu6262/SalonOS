namespace SalonOS.Api.Contracts.Common;

public sealed record ApiResponse<T>(bool Success, T Data, ApiResponseMeta? Meta = null)
{
    public static ApiResponse<T> From(T data, ApiResponseMeta? meta = null) => new(true, data, meta);
}

public sealed record ApiResponseMeta(string? NextCursor = null);
