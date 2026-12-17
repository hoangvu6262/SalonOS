using SalonOS.Application.Abstractions.RoleAssignments;
using SalonOS.Application.Authorization;
using SalonOS.Application.Common;
using SalonOS.Domain.Authorization;

namespace SalonOS.Application.RoleAssignments.ListRoleAssignmentOptions;

public sealed class ListRoleAssignmentOptionsHandler(IAccessEvaluator access, IRoleAssignmentOptionsReader reader)
{
    public async Task<OperationResult<IReadOnlyList<AssignmentOption>>> HandleAsync(
        Guid accountId, Guid organizationId, CancellationToken ct)
    {
        var result = await access.EvaluateAsync(new(
            accountId, organizationId, null, FeatureCodes.Administration,
            PermissionCodes.AdministrationManageAccess, ResourceScopeRequirement.Assignment), ct);
        if (!result.IsSuccess)
            return OperationResult<IReadOnlyList<AssignmentOption>>.Failure(result.Error!);
        return OperationResult<IReadOnlyList<AssignmentOption>>.Success(
            await reader.ReadAsync(organizationId, ct));
    }
}
