using SalonOS.Domain.PayrollCodes;

namespace SalonOS.Application.PayrollCodes.CreatePayrollCode;

public sealed record CreatePayrollCodeCommand(
    string Code,
    string Description,
    EmploymentType EmploymentType,
    PayrollRateTerms Rate);
