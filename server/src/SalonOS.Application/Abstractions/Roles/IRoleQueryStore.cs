namespace SalonOS.Application.Abstractions.Roles;

public sealed record PermissionCatalogItem(
    string Code,
    string FeatureCode,
    string DisplayKey);

public sealed record RoleView(
    Guid Id,
    string Name,
    string? TemplateCode,
    bool IsActive,
    long Version,
    IReadOnlyList<string> Permissions);

public interface IRoleQueryStore
{
    Task<IReadOnlyList<RoleView>> ListAsync(Guid organizationId, CancellationToken cancellationToken);

    Task<IReadOnlyList<PermissionCatalogItem>> ListPermissionCatalogAsync(
        CancellationToken cancellationToken);
}
