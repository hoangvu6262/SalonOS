using SalonOS.Application.Abstractions.PayrollCodes;
using SalonOS.Application.Common;
using SalonOS.Domain.PayrollCodes;

namespace SalonOS.Application.PayrollCodes.UpdatePayrollCode;

public sealed class UpdatePayrollCodeHandler(PayrollCodeAccess access, IPayrollCodeStore store)
{
    public async Task<OperationResult<PayrollCodeView>> HandleAsync(
        Guid accountId,
        Guid organizationId,
        Guid id,
        long expectedVersion,
        string description,
        CancellationToken ct)
    {
        var authorized = await access.EvaluateAsync(accountId, organizationId, ct);
        if (!authorized.IsSuccess)
            return OperationResult<PayrollCodeView>.Failure(authorized.Error!);

        if (expectedVersion <= 0)
            return OperationResult<PayrollCodeView>.Failure(PayrollCodeErrors.Field("expectedVersion", PayrollCodeErrors.InvalidExpectedVersion));
        var errors = PayrollCodeDefinition.ValidateDescription(description);
        if (errors.Count != 0)
            return OperationResult<PayrollCodeView>.Failure(PayrollCodeErrors.Validation(errors));

        return await store.UpdateDescriptionAsync(organizationId, id, expectedVersion, description.Trim(), ct);
    }
}
