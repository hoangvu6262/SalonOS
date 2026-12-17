using SalonOS.Domain.PayrollCodes;

namespace SalonOS.Infrastructure.Persistence.Entities.PayrollCodes;

public sealed record PayrollCodeEntity(
    Guid OrganizationId, Guid Id, string Code, string Description, EmploymentType EmploymentType,
    bool IsActive, long Version);
