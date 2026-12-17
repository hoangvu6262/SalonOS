namespace SalonOS.Application.Abstractions.RoleAssignments;

public sealed record RoleAssignmentView(
    Guid Id,
    Guid MemberId,
    Guid RoleId,
    Guid? BranchId,
    long Version);

public enum RoleAssignmentStoreOutcome
{
    Success,
    NotFound,
    InvalidTarget,
    StaleVersion,
    LastAdministrator,
    ActorNotAuthorized
}

public sealed record RoleAssignmentStoreResult(
    RoleAssignmentStoreOutcome Outcome,
    RoleAssignmentView? Assignment);

public sealed record AssignRoleStoreCommand(
    Guid ActorAccountId,
    Guid ActorMemberId,
    Guid OrganizationId,
    Guid MemberId,
    Guid RoleId,
    Guid? BranchId,
    long? ExpectedVersion,
    string CorrelationId);

public sealed record RemoveAssignmentStoreCommand(
    Guid ActorAccountId,
    Guid ActorMemberId,
    Guid OrganizationId,
    Guid AssignmentId,
    long ExpectedVersion,
    string CorrelationId);

public interface IRoleAssignmentStore
{
    Task<IReadOnlyList<RoleAssignmentView>> ListAsync(
        Guid organizationId, CancellationToken cancellationToken);
    Task<RoleAssignmentStoreResult> AssignAsync(
        AssignRoleStoreCommand command, CancellationToken cancellationToken);
    Task<RoleAssignmentStoreResult> RemoveAsync(
        RemoveAssignmentStoreCommand command, CancellationToken cancellationToken);
}
