using SalonOS.Application.Common;

namespace SalonOS.Application.Authorization;

public static class AuthorizationErrors
{
    public static readonly ApplicationError ScopeNotFound = new(
        "authorization.scope_not_found", "The requested scope was not found.", ErrorKind.NotFound);

    public static readonly ApplicationError FeatureDisabled = new(
        "authorization.feature_disabled", "The feature is disabled.", ErrorKind.Forbidden);

    public static readonly ApplicationError PermissionDenied = new(
        "authorization.permission_denied", "The operation is not permitted.", ErrorKind.Forbidden);

    public static readonly ApplicationError ResourceNotFound = new(
        "authorization.resource_not_found", "The requested resource was not found.", ErrorKind.NotFound);

    public static readonly ApplicationError InvalidRequirement = new(
        "authorization.invalid_requirement", "The authorization requirement is invalid.", ErrorKind.Validation);
}
