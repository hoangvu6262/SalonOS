using SalonOS.Application.Abstractions.PayrollCodes;
using SalonOS.Application.Common;

namespace SalonOS.Application.PayrollCodes.ListPayrollCodes;

public sealed class ListPayrollCodesHandler(PayrollCodeAccess access, IPayrollCodeStore store)
{
    public async Task<OperationResult<IReadOnlyList<PayrollCodeView>>> HandleAsync(
        Guid accountId,
        Guid organizationId,
        string? search,
        CancellationToken ct)
    {
        var authorized = await access.EvaluateAsync(accountId, organizationId, ct);
        if (!authorized.IsSuccess)
            return OperationResult<IReadOnlyList<PayrollCodeView>>.Failure(authorized.Error!);

        return OperationResult<IReadOnlyList<PayrollCodeView>>.Success(
            await store.ListAsync(organizationId, search?.Trim() ?? string.Empty, ct));
    }
}
