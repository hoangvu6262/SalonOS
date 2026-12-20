using SalonOS.Application.Abstractions.Catalogs;
using SalonOS.Application.Common;

namespace SalonOS.Application.Catalogs.PaymentMethods.GetPaymentMethod;

public sealed class GetPaymentMethodHandler(CatalogAccess access, IPaymentMethodStore store)
{
    public async Task<OperationResult<PaymentMethodView>> HandleAsync(
        Guid accountId, Guid organizationId, Guid id, Guid? branchId, CancellationToken ct)
    {
        var authorized = await access.EvaluateViewAsync(accountId, organizationId, branchId, ct);
        if (!authorized.IsSuccess)
            return OperationResult<PaymentMethodView>.Failure(authorized.Error!);

        return await store.GetAsync(organizationId, id, ct);
    }
}
