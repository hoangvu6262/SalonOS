namespace SalonOS.Application.Authorization;

public enum ResourceScopeRequirement
{
    Assignment,
    OwnMember,
    AssignedMember
}

public sealed record AccessRequest(
    Guid AccountId,
    Guid OrganizationId,
    Guid? BranchId,
    string FeatureCode,
    string PermissionCode,
    ResourceScopeRequirement ScopeRequirement,
    Guid? ResourceMemberId = null);
