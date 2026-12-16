namespace SalonOS.Domain.Authorization;

public static class AuthorizationAuditCodes
{
    public const string RoleCreated = "role.created";
    public const string RoleUpdated = "role.updated";
    public const string RoleDisabled = "role.disabled";
    public const string AssignmentChanged = "role_assignment.changed";
    public const string AssignmentRemoved = "role_assignment.removed";
    public const string FeatureChanged = "feature.changed";

    public const string RoleTarget = "role";
    public const string AssignmentTarget = "role_assignment";
    public const string FeatureTarget = "feature";
}
