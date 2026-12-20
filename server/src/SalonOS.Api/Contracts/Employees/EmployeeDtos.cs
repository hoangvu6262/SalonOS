using SalonOS.Application.Abstractions.Employees;

namespace SalonOS.Api.Contracts.Employees;

public sealed record EmployeeBranchResponseDto(Guid Id, Guid BranchId, string BranchName,
    DateOnly EffectiveFrom, DateOnly? EffectiveTo)
{
    internal static EmployeeBranchResponseDto From(EmployeeBranchView value) => new(
        value.Id, value.BranchId, value.BranchName, value.EffectiveFrom, value.EffectiveTo);
}

public sealed record EmployeeResponseDto(Guid Id, string Code, string FullName, string Email, string Phone,
    DateOnly StartDate, DateOnly? TerminationDate, long Version, IReadOnlyList<EmployeeBranchResponseDto> Branches)
{
    internal static EmployeeResponseDto From(EmployeeDirectoryItem value) => new(value.Id, value.Code,
        value.FullName, value.Email, value.Phone, value.StartDate, value.TerminationDate, value.Version,
        value.Branches.Select(EmployeeBranchResponseDto.From).ToArray());
}

public sealed record EmployeeCompensationResponseDto(Guid Id, Guid PayrollCodeId, string PayrollCode,
    string EmploymentType, Guid RevisionId, string Currency, decimal? MonthlyAmount, decimal? HourlyAmount,
    DateOnly EffectiveFrom, DateOnly? EffectiveTo, decimal TravelAllowance)
{
    internal static EmployeeCompensationResponseDto From(EmployeeCompensationView value) => new(value.Id,
        value.PayrollCodeId, value.PayrollCode, value.EmploymentType, value.RevisionId, value.Currency,
        value.MonthlyAmount, value.HourlyAmount, value.EffectiveFrom, value.EffectiveTo, value.TravelAllowance);
}

public sealed record EmployeeBranchInputDto(Guid BranchId, DateOnly EffectiveFrom);
public sealed record EmployeeCompensationInputRequestDto(Guid PayrollCodeId, Guid RevisionId,
    DateOnly EffectiveFrom, decimal TravelAllowance);
public sealed record CreateEmployeeRequestDto(string? Email, string? FullName, string? Phone, DateOnly StartDate,
    IReadOnlyList<EmployeeBranchInputDto>? Branches, EmployeeCompensationInputRequestDto? Compensation);
public sealed record CreateEmployeeResponseDto(EmployeeResponseDto Employee, string InvitationToken);
public sealed record UpdateEmployeeRequestDto(string? FullName, string? Phone, long ExpectedVersion);
public sealed record ChangeEmployeeBranchesRequestDto(DateOnly EffectiveFrom,
    IReadOnlyList<Guid>? BranchIds, long ExpectedVersion, bool AdvanceStartDate = false);
public sealed record ChangeEmployeeCompensationRequestDto(Guid PayrollCodeId, Guid RevisionId,
    DateOnly EffectiveFrom, decimal TravelAllowance, long ExpectedVersion);
public sealed record TerminateEmployeeRequestDto(DateOnly TerminationDate, long ExpectedVersion);
public sealed record InvitationTokenResponseDto(string InvitationToken);
