using SalonOS.Application.Abstractions.Catalogs;
using SalonOS.Application.Common;

namespace SalonOS.Application.Catalogs.PaymentMethods.DeactivatePaymentMethod;

public sealed class DeactivatePaymentMethodHandler(CatalogAccess access, IPaymentMethodStore store)
{
    public async Task<OperationResult<PaymentMethodView>> HandleAsync(
        Guid accountId, Guid organizationId, Guid id, long expectedVersion, CancellationToken ct)
    {
        var authorized = await access.EvaluateManageAsync(accountId, organizationId, ct);
        if (!authorized.IsSuccess)
            return OperationResult<PaymentMethodView>.Failure(authorized.Error!);

        return await store.SetActiveAsync(organizationId, id, expectedVersion, active: false, ct);
    }
}
