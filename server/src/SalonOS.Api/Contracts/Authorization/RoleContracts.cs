using SalonOS.Application.Abstractions.Roles;

namespace SalonOS.Api.Contracts.Authorization;

public sealed record CreateRoleRequest(string Name, IReadOnlyCollection<string> Permissions);

public sealed record UpdateRoleRequest(
    string Name,
    IReadOnlyCollection<string> Permissions,
    long ExpectedVersion);

public sealed record DisableRoleRequest(long ExpectedVersion);

public sealed record RoleResponse(
    Guid Id,
    string Name,
    string? TemplateCode,
    bool IsActive,
    long Version,
    IReadOnlyList<string> Permissions)
{
    public static RoleResponse From(RoleView role) => new(
        role.Id, role.Name, role.TemplateCode, role.IsActive, role.Version, role.Permissions);
}

public sealed record PermissionCatalogResponse(
    string Code,
    string FeatureCode,
    string DisplayKey)
{
    public static PermissionCatalogResponse From(PermissionCatalogItem item) => new(
        item.Code, item.FeatureCode, item.DisplayKey);
}
