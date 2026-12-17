using SalonOS.Application.Abstractions.Roles;
using SalonOS.Application.Authorization;
using SalonOS.Application.Common;
using SalonOS.Domain.Authorization;

namespace SalonOS.Application.Roles.CreateRole;

public sealed record CreateRoleCommand(
    Guid ActorAccountId,
    Guid OrganizationId,
    string Name,
    IReadOnlyCollection<string> Permissions,
    string CorrelationId);

public sealed class CreateRoleHandler(IAccessEvaluator access, IRoleMutationStore roles)
{
    public async Task<OperationResult<RoleView>> HandleAsync(
        CreateRoleCommand command,
        CancellationToken cancellationToken)
    {
        var authorized = await access.EvaluateAsync(new(
            command.ActorAccountId,
            command.OrganizationId,
            null,
            FeatureCodes.Administration,
            PermissionCodes.AdministrationManageAccess,
            ResourceScopeRequirement.Assignment), cancellationToken);
        if (!authorized.IsSuccess)
            return OperationResult<RoleView>.Failure(authorized.Error!);

        RoleDefinition definition;
        try
        {
            definition = RoleDefinition.Create(Guid.NewGuid(), command.Name, command.Permissions);
        }
        catch (ArgumentException error)
        {
            return OperationResult<RoleView>.Failure(new(
                "roles.invalid", error.Message, ErrorKind.Validation));
        }

        if (!definition.Permissions.IsSubsetOf(authorized.Value!.Permissions))
            return OperationResult<RoleView>.Failure(RoleErrors.CannotGrant);

        var stored = await roles.CreateAsync(new(
            command.ActorAccountId,
            authorized.Value.MemberId,
            command.OrganizationId,
            definition.Id,
            definition.Name,
            definition.Permissions.ToArray(),
            command.CorrelationId), cancellationToken);
        return stored.Outcome == RoleStoreOutcome.Success
            ? OperationResult<RoleView>.Success(stored.Role!)
            : OperationResult<RoleView>.Failure(RoleErrors.From(stored.Outcome));
    }
}
