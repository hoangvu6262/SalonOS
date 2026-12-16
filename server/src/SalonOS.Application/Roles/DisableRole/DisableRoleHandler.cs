using SalonOS.Application.Abstractions.Roles;
using SalonOS.Application.Authorization;
using SalonOS.Application.Common;
using SalonOS.Domain.Authorization;

namespace SalonOS.Application.Roles.DisableRole;

public sealed record DisableRoleCommand(
    Guid ActorAccountId,
    Guid OrganizationId,
    Guid RoleId,
    long ExpectedVersion,
    string CorrelationId);

public sealed class DisableRoleHandler(IAccessEvaluator access, IRoleMutationStore roles)
{
    public async Task<OperationResult<RoleView>> HandleAsync(
        DisableRoleCommand command,
        CancellationToken cancellationToken)
    {
        var authorized = await access.EvaluateAsync(new(
            command.ActorAccountId, command.OrganizationId, null,
            FeatureCodes.Administration, PermissionCodes.AdministrationManageAccess,
            ResourceScopeRequirement.Assignment), cancellationToken);
        if (!authorized.IsSuccess)
            return OperationResult<RoleView>.Failure(authorized.Error!);

        var stored = await roles.DisableAsync(new(
            command.ActorAccountId, authorized.Value!.MemberId, command.OrganizationId,
            command.RoleId, command.ExpectedVersion, command.CorrelationId), cancellationToken);
        return stored.Outcome == RoleStoreOutcome.Success
            ? OperationResult<RoleView>.Success(stored.Role!)
            : OperationResult<RoleView>.Failure(RoleErrors.From(stored.Outcome));
    }
}
