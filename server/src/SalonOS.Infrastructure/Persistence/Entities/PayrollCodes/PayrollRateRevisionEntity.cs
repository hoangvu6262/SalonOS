using SalonOS.Domain.PayrollCodes;

namespace SalonOS.Infrastructure.Persistence.Entities.PayrollCodes;

public sealed record PayrollRateRevisionEntity(
    Guid OrganizationId, Guid PayrollCodeId, Guid Id, EmploymentType EmploymentType, DateOnly EffectiveFrom,
    string Currency, decimal? MonthlyAmount, decimal? HourlyAmount, decimal? OvertimeAmountPerHour,
    CommissionMode CommissionMode, decimal? CommissionValue);
