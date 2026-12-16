using SalonOS.Application.Abstractions.RoleAssignments;
using SalonOS.Application.Authorization;
using SalonOS.Application.Common;
using SalonOS.Domain.Authorization;

namespace SalonOS.Application.RoleAssignments.ListAssignments;

public sealed class ListAssignmentsHandler(IAccessEvaluator access, IRoleAssignmentStore assignments)
{
    public async Task<OperationResult<IReadOnlyList<RoleAssignmentView>>> HandleAsync(
        Guid actorAccountId,
        Guid organizationId,
        CancellationToken cancellationToken)
    {
        var authorized = await access.EvaluateAsync(new(
            actorAccountId, organizationId, null, FeatureCodes.Administration,
            PermissionCodes.AdministrationManageAccess, ResourceScopeRequirement.Assignment),
            cancellationToken);
        return authorized.IsSuccess
            ? OperationResult<IReadOnlyList<RoleAssignmentView>>.Success(
                await assignments.ListAsync(organizationId, cancellationToken))
            : OperationResult<IReadOnlyList<RoleAssignmentView>>.Failure(authorized.Error!);
    }
}
