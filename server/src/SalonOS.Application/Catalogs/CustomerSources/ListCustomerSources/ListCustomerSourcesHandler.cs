using SalonOS.Application.Abstractions.Catalogs;
using SalonOS.Application.Common;

namespace SalonOS.Application.Catalogs.CustomerSources.ListCustomerSources;

public sealed class ListCustomerSourcesHandler(CatalogAccess access, ICustomerSourceStore store)
{
    public async Task<OperationResult<IReadOnlyList<CustomerSourceView>>> HandleAsync(
        Guid accountId, Guid organizationId, Guid? branchId, string? search, bool includeInactive, CancellationToken ct)
    {
        var authorized = await (includeInactive
            ? access.EvaluateManageAsync(accountId, organizationId, ct)
            : access.EvaluateViewAsync(accountId, organizationId, branchId, ct));
        if (!authorized.IsSuccess)
            return OperationResult<IReadOnlyList<CustomerSourceView>>.Failure(authorized.Error!);

        return OperationResult<IReadOnlyList<CustomerSourceView>>.Success(
            await store.ListAsync(organizationId, search?.Trim() ?? string.Empty, includeInactive, ct));
    }
}
