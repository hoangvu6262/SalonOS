using SalonOS.Application.Abstractions.Customers;
using SalonOS.Application.Authorization;
using SalonOS.Application.Common;
using SalonOS.Domain.Authorization;

namespace SalonOS.Application.Customers.CreateCustomer;

public sealed class CreateCustomerHandler(CustomerAccess access, ICustomerStore store)
{
    public async Task<OperationResult<Guid>> HandleAsync(Guid account, Guid organization, Guid branch,
        NewCustomer input, CancellationToken ct)
    {
        var result = await access.CheckAsync(account, organization, branch, PermissionCodes.CustomersAdd, ct);
        if (!result.IsSuccess) return OperationResult<Guid>.Failure(result.Error!);
        var scope = result.Value!;
        var errors = input.Contact.Validate();
        if (string.IsNullOrWhiteSpace(input.FullName)) errors["fullName"] = ["customers.name_required"];
        var ids = input.ResponsibleEmployeeIds;
        if (ids.Distinct().Count() != ids.Length) errors["responsibleEmployeeIds"] = [CustomerErrors.InvalidEmployees];
        if (errors.Count > 0) return OperationResult<Guid>.Failure(CustomerErrors.Validation(errors));
        if (ids.Length > 0 && !scope.Employees) return OperationResult<Guid>.Failure(AuthorizationErrors.FeatureDisabled);
        if (input.AcquisitionSourceId.HasValue && !scope.Sources) return OperationResult<Guid>.Failure(AuthorizationErrors.PermissionDenied);
        return await store.CreateAsync(scope, input with { FullName = input.FullName.Trim() }, ct);
    }
}
