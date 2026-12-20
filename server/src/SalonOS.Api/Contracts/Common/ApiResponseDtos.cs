namespace SalonOS.Api.Contracts.Common;

public sealed record ApiResponseDto<T>(bool Success, T Data, ApiResponseMetaDto? Meta = null)
{
    public static ApiResponseDto<T> From(T data, ApiResponseMetaDto? meta = null) => new(true, data, meta);
}

public sealed record ApiResponseMetaDto(string? NextCursor = null);
