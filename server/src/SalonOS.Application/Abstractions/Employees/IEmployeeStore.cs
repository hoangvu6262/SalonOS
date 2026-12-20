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
public sealed record UpdateEmployeeCommand(string FullName, string Phone, long ExpectedVersion);
public sealed record ChangeEmployeeBranchesCommand(DateOnly EffectiveFrom,
    IReadOnlyList<Guid> BranchIds, long ExpectedVersion, bool AdvanceStartDate = false);
public sealed record ChangeEmployeeCompensationCommand(Guid PayrollCodeId, Guid RevisionId,
    DateOnly EffectiveFrom, decimal TravelAllowance, long ExpectedVersion);
public sealed record TerminateEmployeeCommand(DateOnly TerminationDate, long ExpectedVersion);
public sealed record EmployeeCompensationView(Guid Id, Guid PayrollCodeId, string PayrollCode,
    string EmploymentType, Guid RevisionId, string Currency, decimal? MonthlyAmount,
    decimal? HourlyAmount, DateOnly EffectiveFrom, DateOnly? EffectiveTo, decimal TravelAllowance);

public interface IEmployeeStore
{
    Task<IReadOnlyList<EmployeeDirectoryItem>> ListAsync(Guid organizationId, Guid? branchId,
        DateOnly effectiveOn, string search, bool? active, CancellationToken ct);
    Task<OperationResult<EmployeeDirectoryItem>> GetAsync(Guid organizationId, Guid employeeId, CancellationToken ct);
    Task<OperationResult<EmployeeDirectoryItem>> CreateAsync(Guid organizationId, CreateEmployeeData data,
        CancellationToken ct);
    Task<OperationResult<EmployeeDirectoryItem>> UpdateAsync(Guid organizationId, Guid employeeId,
        UpdateEmployeeCommand command, CancellationToken ct);
    Task<OperationResult<EmployeeDirectoryItem>> ChangeBranchesAsync(Guid organizationId, Guid employeeId,
        ChangeEmployeeBranchesCommand command, CancellationToken ct);
    Task<IReadOnlyList<EmployeeCompensationView>> ListCompensationAsync(Guid organizationId,
        Guid employeeId, CancellationToken ct);
    Task<OperationResult<EmployeeCompensationView>> ChangeCompensationAsync(Guid organizationId, Guid employeeId,
        ChangeEmployeeCompensationCommand command, CancellationToken ct);
    Task<OperationResult<EmployeeDirectoryItem>> TerminateAsync(Guid organizationId, Guid employeeId,
        TerminateEmployeeCommand command, DateTimeOffset now, CancellationToken ct);
}
