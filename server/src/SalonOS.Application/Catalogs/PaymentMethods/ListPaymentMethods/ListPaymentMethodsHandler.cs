using SalonOS.Application.Abstractions.Catalogs;
using SalonOS.Application.Common;

namespace SalonOS.Application.Catalogs.PaymentMethods.ListPaymentMethods;

public sealed class ListPaymentMethodsHandler(CatalogAccess access, IPaymentMethodStore store)
{
    public async Task<OperationResult<IReadOnlyList<PaymentMethodView>>> HandleAsync(
        Guid accountId, Guid organizationId, Guid? branchId, string? search, bool includeInactive, CancellationToken ct)
    {
        var authorized = await (includeInactive
            ? access.EvaluateManageAsync(accountId, organizationId, ct)
            : access.EvaluateViewAsync(accountId, organizationId, branchId, ct));
        if (!authorized.IsSuccess)
            return OperationResult<IReadOnlyList<PaymentMethodView>>.Failure(authorized.Error!);

        return OperationResult<IReadOnlyList<PaymentMethodView>>.Success(
            await store.ListAsync(organizationId, search?.Trim() ?? string.Empty, includeInactive, ct));
    }
}
