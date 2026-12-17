using SalonOS.Application.Abstractions.Features;

namespace SalonOS.Api.Contracts.Authorization;

public sealed record SetFeatureStateRequest(bool IsEnabled, long ExpectedVersion);

public sealed record FeatureResponse(
    string Code,
    string DisplayKey,
    bool IsToggleable,
    bool IsEnabled,
    long Version)
{
    public static FeatureResponse From(FeatureView feature) => new(
        feature.Code, feature.DisplayKey, feature.IsToggleable,
        feature.IsEnabled, feature.Version);
}
