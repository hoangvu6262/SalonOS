using SalonOS.Application.Abstractions.Employees;
using SalonOS.Application.Common;

namespace SalonOS.Application.Employees.ChangeEmployeeCompensation;

public sealed class ChangeEmployeeCompensationHandler(EmployeeAccess access, IEmployeeStore store)
{
    public async Task<OperationResult<EmployeeCompensationView>> HandleAsync(Guid accountId, Guid organizationId,
        Guid employeeId, ChangeEmployeeCompensationCommand command, CancellationToken ct)
    {
        var authorized = await access.EditCompensationAsync(accountId, organizationId, ct);
        if (!authorized.IsSuccess) return OperationResult<EmployeeCompensationView>.Failure(authorized.Error!);
        if (command.TravelAllowance < 0)
            return OperationResult<EmployeeCompensationView>.Failure(
                EmployeeErrors.Field("travelAllowance", "employees.travel_allowance_negative"));
        return await store.ChangeCompensationAsync(organizationId, employeeId, command, ct);
    }
}
