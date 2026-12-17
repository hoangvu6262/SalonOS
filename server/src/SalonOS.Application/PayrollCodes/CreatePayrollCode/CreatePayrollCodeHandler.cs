using SalonOS.Application.Abstractions.PayrollCodes;
using SalonOS.Application.Common;
using SalonOS.Domain.PayrollCodes;

namespace SalonOS.Application.PayrollCodes.CreatePayrollCode;

public sealed class CreatePayrollCodeHandler(PayrollCodeAccess access, IPayrollCodeStore store)
{
    public async Task<OperationResult<PayrollCodeView>> HandleAsync(
        Guid accountId,
        Guid organizationId,
        string code,
        string description,
        EmploymentType employmentType,
        PayrollRateTerms rate,
        CancellationToken ct)
    {
        var authorized = await access.EvaluateAsync(accountId, organizationId, ct);
        if (!authorized.IsSuccess)
            return OperationResult<PayrollCodeView>.Failure(authorized.Error!);

        var errors = PayrollCodeDefinition.Validate(code, description);
        foreach (var (field, values) in rate.Validate(employmentType))
            errors.Add(field, values);
        if (errors.Count != 0)
            return OperationResult<PayrollCodeView>.Failure(PayrollCodeErrors.Validation(errors));

        return await store.CreateAsync(organizationId, code.Trim(), description.Trim(), employmentType, rate, ct);
    }
}
