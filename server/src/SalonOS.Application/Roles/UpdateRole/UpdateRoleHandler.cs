using SalonOS.Application.Abstractions.Roles;
using SalonOS.Application.Authorization;
using SalonOS.Application.Common;
using SalonOS.Domain.Authorization;

namespace SalonOS.Application.Roles.UpdateRole;

public sealed record UpdateRoleCommand(
    Guid ActorAccountId,
    Guid OrganizationId,
    Guid RoleId,
    string Name,
    IReadOnlyCollection<string> Permissions,
    long ExpectedVersion,
    string CorrelationId);

public sealed class UpdateRoleHandler(IAccessEvaluator access, IRoleMutationStore roles)
{
    public async Task<OperationResult<RoleView>> HandleAsync(
        UpdateRoleCommand command,
        CancellationToken cancellationToken)
    {
        var authorized = await access.EvaluateAsync(new(
            command.ActorAccountId, command.OrganizationId, null,
            FeatureCodes.Administration, PermissionCodes.AdministrationManageAccess,
            ResourceScopeRequirement.Assignment), cancellationToken);
        if (!authorized.IsSuccess)
            return OperationResult<RoleView>.Failure(authorized.Error!);

        RoleDefinition definition;
        try
        {
            definition = RoleDefinition.Create(command.RoleId, command.Name, command.Permissions);
        }
        catch (ArgumentException error)
        {
            return OperationResult<RoleView>.Failure(new("roles.invalid", error.Message, ErrorKind.Validation));
        }

        if (!definition.Permissions.IsSubsetOf(authorized.Value!.Permissions))
            return OperationResult<RoleView>.Failure(RoleErrors.CannotGrant);

        var stored = await roles.UpdateAsync(new(
            command.ActorAccountId, authorized.Value.MemberId, command.OrganizationId,
            command.RoleId, definition.Name, definition.Permissions.ToArray(),
            command.ExpectedVersion, command.CorrelationId), cancellationToken);
        return stored.Outcome == RoleStoreOutcome.Success
            ? OperationResult<RoleView>.Success(stored.Role!)
            : OperationResult<RoleView>.Failure(RoleErrors.From(stored.Outcome));
    }
}
