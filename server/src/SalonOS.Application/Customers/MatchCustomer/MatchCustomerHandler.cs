using SalonOS.Application.Abstractions.Customers;
using SalonOS.Application.Authorization;
using SalonOS.Application.Common;
using SalonOS.Domain.Authorization;
using SalonOS.Domain.Customers;

namespace SalonOS.Application.Customers.MatchCustomer;

public sealed class MatchCustomerHandler(CustomerAccess access, ICustomerStore store)
{
    public async Task<OperationResult<CustomerMatch>> HandleAsync(Guid account, Guid organization, Guid branch,
        CustomerContact contact, CancellationToken ct)
    {
        var result = await access.CheckAsync(account, organization, branch, PermissionCodes.CustomersView, ct);
        if (!result.IsSuccess) return OperationResult<CustomerMatch>.Failure(result.Error!);
        var scope = result.Value!;
        var errors = contact.Validate();
        if (errors.Count > 0) return OperationResult<CustomerMatch>.Failure(CustomerErrors.Validation(errors));
        return OperationResult<CustomerMatch>.Success(await store.MatchAsync(scope, contact, ct));
    }
}
