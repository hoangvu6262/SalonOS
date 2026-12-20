using SalonOS.Application.Abstractions.Features;

namespace SalonOS.Api.Contracts.Authorization;

public sealed record SetFeatureStateRequestDto(bool IsEnabled, long ExpectedVersion);

public sealed record FeatureResponseDto(
    string Code,
    string DisplayKey,
    bool IsToggleable,
    bool IsEnabled,
    long Version)
{
    public static FeatureResponseDto From(FeatureView feature) => new(
        feature.Code, feature.DisplayKey, feature.IsToggleable,
        feature.IsEnabled, feature.Version);
}
