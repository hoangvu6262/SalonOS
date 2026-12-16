namespace SalonOS.Infrastructure.Persistence.Entities.Organizations;

public sealed record OrganizationEntity(Guid Id, string Name);

public sealed record AccountEntity(Guid Id, string Email);

public sealed record BranchEntity(Guid OrganizationId, Guid Id, string Name, string TimeZone);

public sealed record OrganizationMemberEntity(
    Guid OrganizationId, Guid Id, Guid AccountId, bool IsActive, bool IsInitialAdministrator);

public sealed record BranchMemberEntity(Guid OrganizationId, Guid BranchId, Guid MemberId);
