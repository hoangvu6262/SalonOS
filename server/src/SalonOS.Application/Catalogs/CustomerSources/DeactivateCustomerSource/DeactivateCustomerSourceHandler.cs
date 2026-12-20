using SalonOS.Application.Abstractions.Catalogs;
using SalonOS.Application.Common;

namespace SalonOS.Application.Catalogs.CustomerSources.DeactivateCustomerSource;

public sealed class DeactivateCustomerSourceHandler(CatalogAccess access, ICustomerSourceStore store)
{
    public async Task<OperationResult<CustomerSourceView>> HandleAsync(
        Guid accountId, Guid organizationId, Guid id, long expectedVersion, CancellationToken ct)
    {
        var authorized = await access.EvaluateManageAsync(accountId, organizationId, ct);
        if (!authorized.IsSuccess)
            return OperationResult<CustomerSourceView>.Failure(authorized.Error!);

        return await store.SetActiveAsync(organizationId, id, expectedVersion, active: false, ct);
    }
}
