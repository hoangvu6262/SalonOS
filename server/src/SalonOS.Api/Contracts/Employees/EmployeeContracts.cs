using SalonOS.Application.Abstractions.Employees;

namespace SalonOS.Api.Contracts.Employees;

public sealed record EmployeeBranchResponse(Guid Id, Guid BranchId, string BranchName,
    DateOnly EffectiveFrom, DateOnly? EffectiveTo)
{
    internal static EmployeeBranchResponse From(EmployeeBranchView value) => new(
        value.Id, value.BranchId, value.BranchName, value.EffectiveFrom, value.EffectiveTo);
}

public sealed record EmployeeResponse(Guid Id, string Code, string FullName, string Email, string Phone,
    DateOnly StartDate, DateOnly? TerminationDate, long Version, IReadOnlyList<EmployeeBranchResponse> Branches)
{
    internal static EmployeeResponse From(EmployeeDirectoryItem value) => new(value.Id, value.Code,
        value.FullName, value.Email, value.Phone, value.StartDate, value.TerminationDate, value.Version,
        value.Branches.Select(EmployeeBranchResponse.From).ToArray());
}

public sealed record EmployeeCompensationResponse(Guid Id, Guid PayrollCodeId, string PayrollCode,
    string EmploymentType, Guid RevisionId, string Currency, decimal? MonthlyAmount, decimal? HourlyAmount,
    DateOnly EffectiveFrom, DateOnly? EffectiveTo, decimal TravelAllowance)
{
    internal static EmployeeCompensationResponse From(EmployeeCompensationView value) => new(value.Id,
        value.PayrollCodeId, value.PayrollCode, value.EmploymentType, value.RevisionId, value.Currency,
        value.MonthlyAmount, value.HourlyAmount, value.EffectiveFrom, value.EffectiveTo, value.TravelAllowance);
}

public sealed record EmployeeBranchInput(Guid BranchId, DateOnly EffectiveFrom);
public sealed record EmployeeCompensationInputRequest(Guid PayrollCodeId, Guid RevisionId,
    DateOnly EffectiveFrom, decimal TravelAllowance);
public sealed record CreateEmployeeRequest(string? Email, string? FullName, string? Phone, DateOnly StartDate,
    IReadOnlyList<EmployeeBranchInput>? Branches, EmployeeCompensationInputRequest? Compensation);
public sealed record CreateEmployeeResponse(EmployeeResponse Employee, string InvitationToken);
public sealed record UpdateEmployeeRequest(string? FullName, string? Phone, long ExpectedVersion);
public sealed record ChangeEmployeeBranchesRequest(DateOnly EffectiveFrom,
    IReadOnlyList<Guid>? BranchIds, long ExpectedVersion);
public sealed record ChangeEmployeeCompensationRequest(Guid PayrollCodeId, Guid RevisionId,
    DateOnly EffectiveFrom, decimal TravelAllowance, long ExpectedVersion);
public sealed record TerminateEmployeeRequest(DateOnly TerminationDate, long ExpectedVersion);
public sealed record InvitationTokenResponse(string InvitationToken);
