using SalonOS.Application.Abstractions.Customers;
using SalonOS.Application.Authorization;
using SalonOS.Application.Common;
using SalonOS.Domain.Authorization;

namespace SalonOS.Application.Customers.ListResponsibleEmployees;

public sealed class ListResponsibleEmployeesHandler(CustomerAccess access, ICustomerStore store)
{
    public async Task<OperationResult<IReadOnlyList<EmployeeOption>>> HandleAsync(Guid account, Guid organization, Guid branch,
        CancellationToken ct)
    {
        var result = await access.CheckAsync(account, organization, branch, PermissionCodes.CustomersAdd, ct);
        if (!result.IsSuccess) return OperationResult<IReadOnlyList<EmployeeOption>>.Failure(result.Error!);
        var scope = result.Value!;
        if (!scope.Employees) return OperationResult<IReadOnlyList<EmployeeOption>>.Failure(AuthorizationErrors.FeatureDisabled);
        return OperationResult<IReadOnlyList<EmployeeOption>>.Success(await store.EmployeesAsync(scope, ct));
    }
}
