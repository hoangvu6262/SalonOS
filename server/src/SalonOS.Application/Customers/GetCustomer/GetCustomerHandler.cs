using SalonOS.Application.Abstractions.Customers;
using SalonOS.Application.Authorization;
using SalonOS.Application.Common;
using SalonOS.Domain.Authorization;

namespace SalonOS.Application.Customers.GetCustomer;

public sealed class GetCustomerHandler(CustomerAccess access, ICustomerStore store)
{
    public async Task<OperationResult<CustomerView>> HandleAsync(Guid account, Guid organization, Guid branch,
        Guid id, CancellationToken ct)
    {
        var result = await access.CheckAsync(account, organization, branch, PermissionCodes.CustomersView, ct);
        if (!result.IsSuccess) return OperationResult<CustomerView>.Failure(result.Error!);
        var scope = result.Value!;
        var row = await store.GetAsync(scope, id, ct);
        return row is null ? OperationResult<CustomerView>.Failure(AuthorizationErrors.ResourceNotFound) : OperationResult<CustomerView>.Success(row);
    }
}
