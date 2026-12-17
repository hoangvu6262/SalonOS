using SalonOS.Application.Abstractions.PayrollCodes;
using SalonOS.Application.Common;

namespace SalonOS.Application.PayrollCodes.RetirePayrollCode;

public sealed class RetirePayrollCodeHandler(PayrollCodeAccess access, IPayrollCodeStore store)
{
    public async Task<OperationResult<PayrollCodeView>> HandleAsync(
        Guid accountId,
        Guid organizationId,
        Guid id,
        long expectedVersion,
        CancellationToken ct)
    {
        var authorized = await access.EvaluateAsync(accountId, organizationId, ct);
        if (!authorized.IsSuccess)
            return OperationResult<PayrollCodeView>.Failure(authorized.Error!);

        if (expectedVersion <= 0)
            return OperationResult<PayrollCodeView>.Failure(PayrollCodeErrors.Field("expectedVersion", PayrollCodeErrors.InvalidExpectedVersion));
        return await store.RetireAsync(organizationId, id, expectedVersion, ct);
    }
}
