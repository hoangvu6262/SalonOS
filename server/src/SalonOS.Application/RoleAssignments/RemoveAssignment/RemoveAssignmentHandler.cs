using SalonOS.Application.Abstractions.RoleAssignments;
using SalonOS.Application.Authorization;
using SalonOS.Application.Common;
using SalonOS.Domain.Authorization;

namespace SalonOS.Application.RoleAssignments.RemoveAssignment;

public sealed record RemoveAssignmentCommand(
    Guid ActorAccountId,
    Guid OrganizationId,
    Guid AssignmentId,
    long ExpectedVersion,
    string CorrelationId);

public sealed class RemoveAssignmentHandler(IAccessEvaluator access, IRoleAssignmentStore assignments)
{
    public async Task<OperationResult<RoleAssignmentView>> HandleAsync(
        RemoveAssignmentCommand command,
        CancellationToken cancellationToken)
    {
        var authorized = await access.EvaluateAsync(new(
            command.ActorAccountId, command.OrganizationId, null, FeatureCodes.Administration,
            PermissionCodes.AdministrationManageAccess, ResourceScopeRequirement.Assignment),
            cancellationToken);
        if (!authorized.IsSuccess)
            return OperationResult<RoleAssignmentView>.Failure(authorized.Error!);

        var stored = await assignments.RemoveAsync(new(
            command.ActorAccountId, authorized.Value!.MemberId, command.OrganizationId,
            command.AssignmentId, command.ExpectedVersion, command.CorrelationId), cancellationToken);
        return stored.Outcome == RoleAssignmentStoreOutcome.Success
            ? OperationResult<RoleAssignmentView>.Success(stored.Assignment!)
            : OperationResult<RoleAssignmentView>.Failure(RoleAssignmentErrors.From(stored.Outcome));
    }
}
