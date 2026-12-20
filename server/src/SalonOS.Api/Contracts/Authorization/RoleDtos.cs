using SalonOS.Application.Abstractions.Roles;

namespace SalonOS.Api.Contracts.Authorization;

public sealed record CreateRoleRequestDto(string Name, IReadOnlyCollection<string> Permissions);

public sealed record UpdateRoleRequestDto(
    string Name,
    IReadOnlyCollection<string> Permissions,
    long ExpectedVersion);

public sealed record DisableRoleRequestDto(long ExpectedVersion);

public sealed record RoleResponseDto(
    Guid Id,
    string Name,
    string? TemplateCode,
    bool IsActive,
    long Version,
    IReadOnlyList<string> Permissions)
{
    public static RoleResponseDto From(RoleView role) => new(
        role.Id, role.Name, role.TemplateCode, role.IsActive, role.Version, role.Permissions);
}

public sealed record PermissionCatalogResponseDto(
    string Code,
    string FeatureCode,
    string DisplayKey)
{
    public static PermissionCatalogResponseDto From(PermissionCatalogItem item) => new(
        item.Code, item.FeatureCode, item.DisplayKey);
}
