namespace SalonOS.Api.Contracts.Gmail;

public sealed record StartConsentDto(DateOnly StartDate);
public sealed record ConnectionVersionDto(long Version);
public sealed record CompleteConsentDto(string State, string? Code);
