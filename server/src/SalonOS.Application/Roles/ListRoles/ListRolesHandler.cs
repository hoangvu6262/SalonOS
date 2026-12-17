using SalonOS.Application.Abstractions.Roles;
using SalonOS.Application.Authorization;
using SalonOS.Application.Common;
using SalonOS.Domain.Authorization;

namespace SalonOS.Application.Roles.ListRoles;

public sealed class ListRolesHandler(IAccessEvaluator access, IRoleQueryStore roles)
{
    public async Task<OperationResult<IReadOnlyList<RoleView>>> HandleAsync(
        Guid actorAccountId,
        Guid organizationId,
        CancellationToken cancellationToken)
    {
        var authorized = await access.EvaluateAsync(new(
            actorAccountId, organizationId, null, FeatureCodes.Administration,
            PermissionCodes.AdministrationManageAccess, ResourceScopeRequirement.Assignment),
            cancellationToken);
        return authorized.IsSuccess
            ? OperationResult<IReadOnlyList<RoleView>>.Success(
                await roles.ListAsync(organizationId, cancellationToken))
            : OperationResult<IReadOnlyList<RoleView>>.Failure(authorized.Error!);
    }
}
