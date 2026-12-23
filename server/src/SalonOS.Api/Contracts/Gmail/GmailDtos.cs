namespace SalonOS.Api.Contracts.Gmail;

public sealed record StartConsentDto(DateOnly StartDate);
public sealed record ConnectionVersionDto(long Version);
public sealed record CompleteConsentDto(string State, string? Code);
public sealed record RoutingDto(long Version, SourceDto[] Sources);
public sealed record SourceDto(string Provider, Guid CustomerSourceId, bool Enabled, BranchDto[] Branches, StaffDto[] Staff);
public sealed record BranchDto(Guid BranchId, string? StoreId, string? SalonName, string? Address);
public sealed record StaffDto(Guid EmployeeId, string Alias);
