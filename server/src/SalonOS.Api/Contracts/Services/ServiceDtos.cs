namespace SalonOS.Api.Contracts.Services;

public sealed record ServiceDto(string Code, string Name, int? DefaultMinutes, bool IsActive, long ExpectedVersion = 0);
public sealed record OfferingDto(bool Enabled, int? DurationMinutes, int? BufferMinutes,
    Guid[]? EmployeeIds, long ExpectedVersion);
public sealed record BufferDto(int? BufferMinutes, long ExpectedVersion);
