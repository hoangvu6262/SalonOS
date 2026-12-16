using SalonOS.Application.Abstractions.RoleAssignments;
using SalonOS.Application.Common;

namespace SalonOS.Application.RoleAssignments;

internal static class RoleAssignmentErrors
{
    internal static ApplicationError From(RoleAssignmentStoreOutcome outcome) => outcome switch
    {
        RoleAssignmentStoreOutcome.NotFound => new("role_assignments.not_found", "The role assignment was not found.", ErrorKind.NotFound),
        RoleAssignmentStoreOutcome.InvalidTarget => new("role_assignments.invalid_target", "The member, role, or branch is invalid.", ErrorKind.Validation),
        RoleAssignmentStoreOutcome.StaleVersion => new("role_assignments.stale_version", "The role assignment has changed.", ErrorKind.Conflict),
        RoleAssignmentStoreOutcome.LastAdministrator => new("role_assignments.last_administrator", "The organization must retain an administrator.", ErrorKind.Conflict),
        RoleAssignmentStoreOutcome.ActorNotAuthorized => Authorization.AuthorizationErrors.PermissionDenied,
        _ => throw new ArgumentOutOfRangeException(nameof(outcome), outcome, null)
    };
}
