namespace SalonOS.Application.Abstractions.RoleAssignments;

public sealed record AssignmentBranch(Guid Id, string Name);
public sealed record AssignmentOption(Guid MemberId, string Email, IReadOnlyList<AssignmentBranch> Branches);
public interface IRoleAssignmentOptionsReader
{
    Task<IReadOnlyList<AssignmentOption>> ReadAsync(Guid organizationId, CancellationToken ct);
}
