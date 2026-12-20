using SalonOS.Application.Abstractions.Catalogs;
using SalonOS.Application.Common;
using SalonOS.Domain.Catalogs;

namespace SalonOS.Application.Catalogs.CustomerSources.UpdateCustomerSource;

public sealed class UpdateCustomerSourceHandler(CatalogAccess access, ICustomerSourceStore store)
{
    public async Task<OperationResult<CustomerSourceView>> HandleAsync(
        Guid accountId, Guid organizationId, Guid id, long expectedVersion, CustomerSourceTerms terms, CancellationToken ct)
    {
        var authorized = await access.EvaluateManageAsync(accountId, organizationId, ct);
        if (!authorized.IsSuccess)
            return OperationResult<CustomerSourceView>.Failure(authorized.Error!);

        terms = terms.Normalize();
        var errors = terms.Validate();
        if (errors.Count != 0)
            return OperationResult<CustomerSourceView>.Failure(CatalogErrors.Validation(errors));

        return await store.UpdateAsync(organizationId, id, expectedVersion, terms, ct);
    }
}
