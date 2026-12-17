using SalonOS.Application.Abstractions.Roles;
using SalonOS.Application.Common;

namespace SalonOS.Application.Roles;

internal static class RoleErrors
{
    internal static readonly ApplicationError CannotGrant = new(
        "authorization.cannot_grant_permission",
        "A role cannot contain permissions outside the actor's authority.",
        ErrorKind.Forbidden);

    internal static ApplicationError From(RoleStoreOutcome outcome) => outcome switch
    {
        RoleStoreOutcome.NotFound => new("roles.not_found", "The role was not found.", ErrorKind.NotFound),
        RoleStoreOutcome.DuplicateName => new("roles.duplicate_name", "A role with this name already exists.", ErrorKind.Conflict),
        RoleStoreOutcome.StaleVersion => new("roles.stale_version", "The role has changed.", ErrorKind.Conflict),
        RoleStoreOutcome.AssignedRole => new("roles.has_assignments", "Reassign members before disabling the role.", ErrorKind.Conflict),
        RoleStoreOutcome.LastAdministrator => new("roles.last_administrator", "The organization must retain an administrator.", ErrorKind.Conflict),
        RoleStoreOutcome.ActorNotAuthorized => Authorization.AuthorizationErrors.PermissionDenied,
        _ => throw new ArgumentOutOfRangeException(nameof(outcome), outcome, null)
    };
}
