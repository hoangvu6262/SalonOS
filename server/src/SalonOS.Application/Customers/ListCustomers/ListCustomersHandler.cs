using SalonOS.Application.Abstractions.Customers;
using SalonOS.Application.Authorization;
using SalonOS.Application.Common;
using SalonOS.Domain.Authorization;

namespace SalonOS.Application.Customers.ListCustomers;

public sealed class ListCustomersHandler(CustomerAccess access, ICustomerStore store)
{
    public async Task<OperationResult<IReadOnlyList<CustomerView>>> HandleAsync(Guid account, Guid organization, Guid branch,
        string? search, CancellationToken ct)
    {
        var result = await access.CheckAsync(account, organization, branch, PermissionCodes.CustomersView, ct);
        if (!result.IsSuccess) return OperationResult<IReadOnlyList<CustomerView>>.Failure(result.Error!);
        var scope = result.Value!;
        return OperationResult<IReadOnlyList<CustomerView>>.Success(await store.ListAsync(scope, search?.Trim() ?? "", ct));
    }
}
