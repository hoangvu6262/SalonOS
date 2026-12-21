using SalonOS.Application.Abstractions.Customers;

namespace SalonOS.Api.Contracts.Customers;

public sealed record ContactRequestDto(string? Phone, string? Email);
public sealed record CreateCustomerRequestDto(string? FullName, string? Phone, string? Email,
    Guid? AcquisitionSourceId, Guid[]? ResponsibleEmployeeIds)
{
    public NewCustomer ToInput() => new(FullName ?? "", new(Phone, Email), AcquisitionSourceId, ResponsibleEmployeeIds ?? []);
}
public sealed record CreatedCustomerDto(Guid Id);

public sealed record ResponsibleEmployeeDto(Guid Id, string Code, string FullName)
{
    public static ResponsibleEmployeeDto From(EmployeeOption item) => new(item.Id, item.Code, item.FullName);
}

public sealed record CustomerResponseDto(Guid Id, string Code, string FullName, string? Phone, string? Email,
    Guid? AcquisitionSourceId, IReadOnlyList<ResponsibleEmployeeDto> ResponsibleEmployees)
{
    public static CustomerResponseDto From(CustomerView row) => new(row.Id, row.Code, row.FullName, row.Phone,
        row.Email, row.AcquisitionSourceId, row.ResponsibleEmployees.Select(ResponsibleEmployeeDto.From).ToArray());
}

public sealed record CustomerMatchDto(string Outcome, IReadOnlyList<CustomerResponseDto> Matches)
{
    public static CustomerMatchDto From(CustomerMatch result) =>
        new(result.Outcome, result.Matches.Select(CustomerResponseDto.From).ToArray());
}
