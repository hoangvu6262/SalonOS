using SalonOS.Application.Abstractions.Employees;
using SalonOS.Application.Common;

namespace SalonOS.Application.Employees.ChangeEmployeeBranches;

public sealed class ChangeEmployeeBranchesHandler(EmployeeAccess access, IEmployeeStore store)
{
    public async Task<OperationResult<EmployeeDirectoryItem>> HandleAsync(Guid accountId, Guid organizationId,
        Guid employeeId, ChangeEmployeeBranchesCommand command, CancellationToken ct)
    {
        var authorized = await access.EditAsync(accountId, organizationId, ct);
        if (!authorized.IsSuccess) return OperationResult<EmployeeDirectoryItem>.Failure(authorized.Error!);
        if (command.BranchIds.Count == 0 || command.BranchIds.Distinct().Count() != command.BranchIds.Count)
            return OperationResult<EmployeeDirectoryItem>.Failure(EmployeeErrors.InvalidBranch);
        return await store.ChangeBranchesAsync(organizationId, employeeId, command, ct);
    }
}
