using Microsoft.EntityFrameworkCore;
using SalonOS.Application.Abstractions.Roles;

namespace SalonOS.Infrastructure.Persistence.Roles;

public sealed class RoleQueryStore(SalonOSDbContext db) : IRoleQueryStore
{
    public async Task<IReadOnlyList<RoleView>> ListAsync(
        Guid organizationId,
        CancellationToken cancellationToken)
    {
        var roles = await db.Roles.AsNoTracking()
            .Where(role => role.OrganizationId == organizationId)
            .OrderBy(role => role.Name)
            .ThenBy(role => role.Id)
            .ToListAsync(cancellationToken);
        var grants = await db.RolePermissions.AsNoTracking()
            .Where(grant => grant.OrganizationId == organizationId)
            .ToListAsync(cancellationToken);
        return roles.Select(role => new RoleView(
            role.Id,
            role.Name,
            role.TemplateCode,
            role.IsActive,
            role.Version,
            grants.Where(grant => grant.RoleId == role.Id)
                .Select(grant => grant.PermissionCode)
                .Order(StringComparer.Ordinal)
                .ToArray())).ToArray();
    }

    public async Task<IReadOnlyList<PermissionCatalogItem>> ListPermissionCatalogAsync(
        CancellationToken cancellationToken) =>
        await db.Permissions.AsNoTracking()
            .OrderBy(permission => permission.FeatureCode)
            .ThenBy(permission => permission.Code)
            .Select(permission => new PermissionCatalogItem(
                permission.Code, permission.FeatureCode, permission.DisplayKey))
            .ToListAsync(cancellationToken);
}
