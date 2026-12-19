using SalonOS.Application.Abstractions.Employees;
using SalonOS.Application.Common;

namespace SalonOS.Application.Employees.TerminateEmployee;

public sealed class TerminateEmployeeHandler(EmployeeAccess access, IEmployeeStore store, TimeProvider clock)
{
    public async Task<OperationResult<EmployeeDirectoryItem>> HandleAsync(Guid accountId, Guid organizationId,
        Guid employeeId, TerminateEmployeeCommand command, CancellationToken ct)
    {
        var authorized = await access.EditAsync(accountId, organizationId, ct);
        return authorized.IsSuccess
            ? await store.TerminateAsync(organizationId, employeeId, command, clock.GetUtcNow(), ct)
            : OperationResult<EmployeeDirectoryItem>.Failure(authorized.Error!);
    }
}
