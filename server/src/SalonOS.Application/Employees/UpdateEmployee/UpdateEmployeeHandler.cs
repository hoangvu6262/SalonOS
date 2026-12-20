using SalonOS.Application.Abstractions.Employees;
using SalonOS.Application.Common;
using SalonOS.Domain.Employees;

namespace SalonOS.Application.Employees.UpdateEmployee;

public sealed class UpdateEmployeeHandler(EmployeeAccess access, IEmployeeStore store)
{
    public async Task<OperationResult<EmployeeDirectoryItem>> HandleAsync(Guid accountId, Guid organizationId,
        Guid employeeId, UpdateEmployeeCommand command, CancellationToken ct)
    {
        var authorized = await access.EditAsync(accountId, organizationId, ct);
        if (!authorized.IsSuccess) return OperationResult<EmployeeDirectoryItem>.Failure(authorized.Error!);
        var errors = EmployeeDefinition.Validate(command.FullName, command.Phone, DateOnly.MinValue, null);
        if (errors.Count != 0) return OperationResult<EmployeeDirectoryItem>.Failure(EmployeeErrors.Validation(errors));
        return await store.UpdateAsync(organizationId, employeeId,
            command with { FullName = command.FullName.Trim(), Phone = command.Phone.Trim() }, ct);
    }
}
