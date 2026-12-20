namespace SalonOS.Infrastructure.Persistence.Entities.Employees;

public sealed record OrganizationEmployeeCounterEntity(Guid OrganizationId, long NextValue);
public sealed record EmployeeEntity(Guid OrganizationId, Guid Id, Guid MemberId, string EmployeeCode,
    string FullName, string Phone, DateOnly StartDate, DateOnly? TerminationDate, long Version);
public sealed record EmployeeBranchAssignmentEntity(Guid OrganizationId, Guid Id, Guid EmployeeId,
    Guid BranchId, DateOnly EffectiveFrom, DateOnly? EffectiveTo);
public sealed record EmployeeCompensationEntity(Guid OrganizationId, Guid Id, Guid EmployeeId,
    Guid PayrollCodeId, Guid PayrollRateRevisionId, DateOnly EffectiveFrom, DateOnly? EffectiveTo,
    decimal TravelAllowance);
public sealed record EmployeeInvitationEntity(Guid OrganizationId, Guid Id, Guid EmployeeId, Guid AccountId,
    string TokenHash, DateTimeOffset ExpiresAt, DateTimeOffset CreatedAt,
    DateTimeOffset? AcceptedAt, DateTimeOffset? RevokedAt);
