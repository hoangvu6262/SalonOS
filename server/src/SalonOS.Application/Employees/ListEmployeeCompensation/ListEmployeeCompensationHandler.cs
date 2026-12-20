using SalonOS.Application.Abstractions.Employees;
using SalonOS.Application.Common;

namespace SalonOS.Application.Employees.ListEmployeeCompensation;

public sealed class ListEmployeeCompensationHandler(EmployeeAccess access, IEmployeeStore store)
{
    public async Task<OperationResult<IReadOnlyList<EmployeeCompensationView>>> HandleAsync(Guid accountId,
        Guid organizationId, Guid employeeId, CancellationToken ct)
    {
        var authorized = await access.ViewCompensationAsync(accountId, organizationId, ct);
        return authorized.IsSuccess
            ? OperationResult<IReadOnlyList<EmployeeCompensationView>>.Success(
                await store.ListCompensationAsync(organizationId, employeeId, ct))
            : OperationResult<IReadOnlyList<EmployeeCompensationView>>.Failure(authorized.Error!);
    }
}
