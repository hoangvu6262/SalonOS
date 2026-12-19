using SalonOS.Application.Abstractions.Employees;
using SalonOS.Application.Common;

namespace SalonOS.Application.Employees.GetEmployee;

public sealed class GetEmployeeHandler(EmployeeAccess access, IEmployeeStore store)
{
    public async Task<OperationResult<EmployeeDirectoryItem>> HandleAsync(Guid accountId, Guid organizationId,
        Guid employeeId, CancellationToken ct)
    {
        var authorized = await access.DirectoryAsync(accountId, organizationId, null, ct);
        return authorized.IsSuccess
            ? await store.GetAsync(organizationId, employeeId, ct)
            : OperationResult<EmployeeDirectoryItem>.Failure(authorized.Error!);
    }
}
