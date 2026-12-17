namespace SalonOS.Application.Authorization;

public sealed record AccessRoleSource(
    Guid RoleId,
    string RoleName,
    Guid? BranchId,
    long AssignmentVersion);

public sealed record AccessSnapshot(
    Guid AccountId,
    Guid OrganizationId,
    Guid MemberId,
    Guid? BranchId,
    IReadOnlySet<string> EnabledFeatures,
    IReadOnlySet<string> Permissions,
    IReadOnlyList<AccessRoleSource> Sources);
