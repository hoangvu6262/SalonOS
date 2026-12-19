using SalonOS.Application.Common;

namespace SalonOS.Application.Abstractions.Employees;

public sealed record EmployeeBranchView(Guid Id, Guid BranchId, string BranchName,
    DateOnly EffectiveFrom, DateOnly? EffectiveTo);
public sealed record EmployeeDirectoryItem(Guid Id, string Code, string FullName, string Email, string Phone,
    DateOnly StartDate, DateOnly? TerminationDate, long Version, IReadOnlyList<EmployeeBranchView> Branches);
public sealed record NewEmployeeBranch(Guid BranchId, DateOnly EffectiveFrom);
public sealed record EmployeeCompensationInput(Guid PayrollCodeId, Guid RevisionId,
    DateOnly EffectiveFrom, decimal TravelAllowance);
public sealed record CreateEmployeeCommand(string Email, string FullName, string Phone, DateOnly StartDate,
    IReadOnlyList<NewEmployeeBranch> Branches, EmployeeCompensationInput Compensation);
public sealed record CreateEmployeeData(string Email, string FullName, string Phone, DateOnly StartDate,
    IReadOnlyList<NewEmployeeBranch> Branches, EmployeeCompensationInput Compensation,
    string InvitationTokenHash, DateTimeOffset InvitationCreatedAt, DateTimeOffset InvitationExpiresAt);
public sealed record CreatedEmployee(EmployeeDirectoryItem Employee, string InvitationToken);

public interface IEmployeeStore
{
    Task<IReadOnlyList<EmployeeDirectoryItem>> ListAsync(Guid organizationId, Guid? branchId,
        DateOnly effectiveOn, string search, bool? active, CancellationToken ct);
    Task<OperationResult<EmployeeDirectoryItem>> GetAsync(Guid organizationId, Guid employeeId, CancellationToken ct);
    Task<OperationResult<EmployeeDirectoryItem>> CreateAsync(Guid organizationId, CreateEmployeeData data,
        CancellationToken ct);
}
