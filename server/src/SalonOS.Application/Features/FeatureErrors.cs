using SalonOS.Application.Abstractions.Features;
using SalonOS.Application.Common;

namespace SalonOS.Application.Features;

internal static class FeatureErrors
{
    internal static ApplicationError From(FeatureStoreOutcome outcome) => outcome switch
    {
        FeatureStoreOutcome.NotFound => new("features.not_found", "The feature was not found.", ErrorKind.NotFound),
        FeatureStoreOutcome.NotToggleable => new("features.not_toggleable", "The feature cannot be disabled.", ErrorKind.Validation),
        FeatureStoreOutcome.StaleVersion => new("features.stale_version", "The feature setting has changed.", ErrorKind.Conflict),
        FeatureStoreOutcome.ActorNotAuthorized => Authorization.AuthorizationErrors.PermissionDenied,
        _ => throw new ArgumentOutOfRangeException(nameof(outcome), outcome, null)
    };
}
