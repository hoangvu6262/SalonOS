using SalonOS.Application.Authorization;

namespace SalonOS.Api.Contracts.Authorization;

public sealed record AccessRoleSourceResponseDto(
    Guid RoleId,
    string RoleName,
    Guid? BranchId,
    long AssignmentVersion);

public sealed record AccessContextResponseDto(
    Guid OrganizationId,
    Guid MemberId,
    Guid? BranchId,
    IReadOnlyList<string> EnabledFeatures,
    IReadOnlyList<string> Permissions,
    IReadOnlyList<AccessRoleSourceResponseDto> Sources)
{
    public static AccessContextResponseDto From(AccessSnapshot snapshot) => new(
        snapshot.OrganizationId,
        snapshot.MemberId,
        snapshot.BranchId,
        snapshot.EnabledFeatures.Order(StringComparer.Ordinal).ToArray(),
        snapshot.Permissions.Order(StringComparer.Ordinal).ToArray(),
        snapshot.Sources.Select(source => new AccessRoleSourceResponseDto(
            source.RoleId, source.RoleName, source.BranchId, source.AssignmentVersion)).ToArray());
}
