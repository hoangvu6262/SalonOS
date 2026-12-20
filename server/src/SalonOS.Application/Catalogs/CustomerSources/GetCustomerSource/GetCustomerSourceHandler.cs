using SalonOS.Application.Abstractions.Catalogs;
using SalonOS.Application.Common;

namespace SalonOS.Application.Catalogs.CustomerSources.GetCustomerSource;

public sealed class GetCustomerSourceHandler(CatalogAccess access, ICustomerSourceStore store)
{
    public async Task<OperationResult<CustomerSourceView>> HandleAsync(
        Guid accountId, Guid organizationId, Guid id, Guid? branchId, CancellationToken ct)
    {
        var authorized = await access.EvaluateViewAsync(accountId, organizationId, branchId, ct);
        if (!authorized.IsSuccess)
            return OperationResult<CustomerSourceView>.Failure(authorized.Error!);

        return await store.GetAsync(organizationId, id, ct);
    }
}
