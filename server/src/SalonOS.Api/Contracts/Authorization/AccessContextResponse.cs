using SalonOS.Application.Authorization;

namespace SalonOS.Api.Contracts.Authorization;

public sealed record AccessRoleSourceResponse(
    Guid RoleId,
    string RoleName,
    Guid? BranchId,
    long AssignmentVersion);

public sealed record AccessContextResponse(
    Guid OrganizationId,
    Guid MemberId,
    Guid? BranchId,
    IReadOnlyList<string> EnabledFeatures,
    IReadOnlyList<string> Permissions,
    IReadOnlyList<AccessRoleSourceResponse> Sources)
{
    public static AccessContextResponse From(AccessSnapshot snapshot) => new(
        snapshot.OrganizationId,
        snapshot.MemberId,
        snapshot.BranchId,
        snapshot.EnabledFeatures.Order(StringComparer.Ordinal).ToArray(),
        snapshot.Permissions.Order(StringComparer.Ordinal).ToArray(),
        snapshot.Sources.Select(source => new AccessRoleSourceResponse(
            source.RoleId, source.RoleName, source.BranchId, source.AssignmentVersion)).ToArray());
}
