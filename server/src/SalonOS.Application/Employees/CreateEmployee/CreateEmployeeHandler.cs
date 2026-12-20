using SalonOS.Application.Abstractions.Employees;
using SalonOS.Application.Common;
using SalonOS.Application.Employees.Invitations;
using SalonOS.Domain.Authentication;
using SalonOS.Domain.Employees;

namespace SalonOS.Application.Employees.CreateEmployee;

public sealed class CreateEmployeeHandler(EmployeeAccess access, IEmployeeStore store, TimeProvider clock)
{
    private static readonly TimeSpan InvitationLifetime = TimeSpan.FromHours(72);

    public async Task<OperationResult<CreatedEmployee>> HandleAsync(Guid accountId, Guid organizationId,
        CreateEmployeeCommand command, CancellationToken ct)
    {
        var employeeAccess = await access.CreateAsync(accountId, organizationId, ct);
        if (!employeeAccess.IsSuccess) return OperationResult<CreatedEmployee>.Failure(employeeAccess.Error!);
        var compensationAccess = await access.EditCompensationAsync(accountId, organizationId, ct);
        if (!compensationAccess.IsSuccess) return OperationResult<CreatedEmployee>.Failure(compensationAccess.Error!);

        var errors = EmployeeDefinition.Validate(command.FullName, command.Phone, command.StartDate, null);
        if (string.IsNullOrWhiteSpace(command.Email)) errors["email"] = ["employees.email_required"];
        if (command.Branches.Count == 0) errors["branches"] = ["employees.branch_required"];
        if (command.Branches.Any(x => x.EffectiveFrom < command.StartDate))
            errors["branches"] = ["employees.branch_before_start"];
        if (command.Compensation.EffectiveFrom < command.StartDate)
            errors["compensation.effectiveFrom"] = ["employees.compensation_before_start"];
        if (command.Compensation.TravelAllowance < 0)
            errors["compensation.travelAllowance"] = ["employees.travel_allowance_negative"];
        if (errors.Count != 0) return OperationResult<CreatedEmployee>.Failure(EmployeeErrors.Validation(errors));

        var token = EmployeeInvitationToken.Generate();
        var now = clock.GetUtcNow();
        var data = new CreateEmployeeData(AccountEmail.Normalize(command.Email), command.FullName.Trim(),
            command.Phone.Trim(), command.StartDate, command.Branches, command.Compensation,
            EmployeeInvitationToken.Digest(token), now, now.Add(InvitationLifetime));
        var created = await store.CreateAsync(organizationId, data, ct);
        return created.Map(employee => new CreatedEmployee(employee, token));
    }
}
