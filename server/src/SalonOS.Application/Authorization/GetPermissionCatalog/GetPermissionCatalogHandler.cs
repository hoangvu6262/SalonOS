using SalonOS.Application.Abstractions.Roles;
using SalonOS.Application.Common;
using SalonOS.Domain.Authorization;

namespace SalonOS.Application.Authorization.GetPermissionCatalog;

public sealed class GetPermissionCatalogHandler(IAccessEvaluator access, IRoleQueryStore roles)
{
    public async Task<OperationResult<IReadOnlyList<PermissionCatalogItem>>> HandleAsync(
        Guid actorAccountId,
        Guid organizationId,
        CancellationToken cancellationToken)
    {
        var authorized = await access.EvaluateAsync(new(
            actorAccountId, organizationId, null, FeatureCodes.Administration,
            PermissionCodes.AdministrationManageAccess, ResourceScopeRequirement.Assignment),
            cancellationToken);
        return authorized.IsSuccess
            ? OperationResult<IReadOnlyList<PermissionCatalogItem>>.Success(
                await roles.ListPermissionCatalogAsync(cancellationToken))
            : OperationResult<IReadOnlyList<PermissionCatalogItem>>.Failure(authorized.Error!);
    }
}
