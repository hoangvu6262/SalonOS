using SalonOS.Application.Abstractions.PayrollCodes;
using SalonOS.Application.Common;

namespace SalonOS.Application.PayrollCodes.ReadPayrollRateHistory;

public sealed class ReadPayrollRateHistoryHandler(PayrollCodeAccess access, IPayrollCodeStore store)
{
    public async Task<OperationResult<IReadOnlyList<PayrollRateView>>> HandleAsync(
        Guid accountId,
        Guid organizationId,
        Guid id,
        CancellationToken ct)
    {
        var authorized = await access.EvaluateAsync(accountId, organizationId, ct);
        if (!authorized.IsSuccess)
            return OperationResult<IReadOnlyList<PayrollRateView>>.Failure(authorized.Error!);

        return await store.HistoryAsync(organizationId, id, ct);
    }
}
