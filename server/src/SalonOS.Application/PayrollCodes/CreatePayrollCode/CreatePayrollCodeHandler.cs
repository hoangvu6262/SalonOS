using SalonOS.Application.Abstractions.PayrollCodes;
using SalonOS.Application.Common;
using SalonOS.Domain.PayrollCodes;

namespace SalonOS.Application.PayrollCodes.CreatePayrollCode;

public sealed class CreatePayrollCodeHandler(PayrollCodeAccess access, IPayrollCodeStore store)
{
    public async Task<OperationResult<PayrollCodeView>> HandleAsync(
        Guid accountId,
        Guid organizationId,
        CreatePayrollCodeCommand command,
        CancellationToken ct)
    {
        var authorized = await access.EvaluateAsync(accountId, organizationId, ct);
        if (!authorized.IsSuccess)
            return OperationResult<PayrollCodeView>.Failure(authorized.Error!);

        var errors = PayrollCodeDefinition.Validate(command.Code, command.Description);
        foreach (var (field, values) in command.Rate.Validate(command.EmploymentType))
            errors.Add(field, values);
        if (errors.Count != 0)
            return OperationResult<PayrollCodeView>.Failure(PayrollCodeErrors.Validation(errors));

        return await store.CreateAsync(
            organizationId,
            command.Code.Trim(),
            command.Description.Trim(),
            command.EmploymentType,
            command.Rate,
            ct);
    }
}
