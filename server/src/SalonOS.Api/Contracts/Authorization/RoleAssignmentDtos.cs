using SalonOS.Application.Abstractions.RoleAssignments;

namespace SalonOS.Api.Contracts.Authorization;

public sealed record AssignRoleRequestDto(Guid RoleId, Guid? BranchId, long? ExpectedVersion);

public sealed record RoleAssignmentResponseDto(
    Guid Id,
    Guid MemberId,
    Guid RoleId,
    Guid? BranchId,
    long Version)
{
    public static RoleAssignmentResponseDto From(RoleAssignmentView assignment) => new(
        assignment.Id, assignment.MemberId, assignment.RoleId,
        assignment.BranchId, assignment.Version);
}
