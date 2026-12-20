using SalonOS.Application.Abstractions.Catalogs;
using SalonOS.Application.Common;
using SalonOS.Domain.Catalogs;

namespace SalonOS.Application.Catalogs.PaymentMethods.UpdatePaymentMethod;

public sealed class UpdatePaymentMethodHandler(CatalogAccess access, IPaymentMethodStore store)
{
    public async Task<OperationResult<PaymentMethodView>> HandleAsync(
        Guid accountId, Guid organizationId, Guid id, long expectedVersion, PaymentMethodTerms terms, CancellationToken ct)
    {
        var authorized = await access.EvaluateManageAsync(accountId, organizationId, ct);
        if (!authorized.IsSuccess)
            return OperationResult<PaymentMethodView>.Failure(authorized.Error!);

        terms = terms.Normalize();
        var errors = terms.Validate();
        if (errors.Count != 0)
            return OperationResult<PaymentMethodView>.Failure(CatalogErrors.Validation(errors));

        return await store.UpdateAsync(organizationId, id, expectedVersion, terms, ct);
    }
}
