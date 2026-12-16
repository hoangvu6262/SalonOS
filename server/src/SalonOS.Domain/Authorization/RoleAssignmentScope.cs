namespace SalonOS.Domain.Authorization;

public readonly record struct RoleAssignmentScope(Guid? BranchId)
{
    public static RoleAssignmentScope Organization => new(null);

    public static RoleAssignmentScope Branch(Guid branchId) => branchId == Guid.Empty
        ? throw new ArgumentException("A branch ID is required.", nameof(branchId))
        : new(branchId);
}
