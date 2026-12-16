namespace SalonOS.Application.Abstractions.Roles;

public enum RoleStoreOutcome
{
    Success,
    NotFound,
    DuplicateName,
    StaleVersion,
    AssignedRole,
    LastAdministrator,
    ActorNotAuthorized
}

public sealed record RoleStoreResult(RoleStoreOutcome Outcome, RoleView? Role);

public sealed record CreateRoleStoreCommand(
    Guid ActorAccountId,
    Guid ActorMemberId,
    Guid OrganizationId,
    Guid RoleId,
    string Name,
    IReadOnlyCollection<string> Permissions,
    string CorrelationId);

public sealed record UpdateRoleStoreCommand(
    Guid ActorAccountId,
    Guid ActorMemberId,
    Guid OrganizationId,
    Guid RoleId,
    string Name,
    IReadOnlyCollection<string> Permissions,
    long ExpectedVersion,
    string CorrelationId);

public sealed record DisableRoleStoreCommand(
    Guid ActorAccountId,
    Guid ActorMemberId,
    Guid OrganizationId,
    Guid RoleId,
    long ExpectedVersion,
    string CorrelationId);

public interface IRoleMutationStore
{
    Task<RoleStoreResult> CreateAsync(CreateRoleStoreCommand command, CancellationToken cancellationToken);
    Task<RoleStoreResult> UpdateAsync(UpdateRoleStoreCommand command, CancellationToken cancellationToken);
    Task<RoleStoreResult> DisableAsync(DisableRoleStoreCommand command, CancellationToken cancellationToken);
}
