using SalonOS.Application.Abstractions.Employees;

namespace SalonOS.Api.Contracts.Employees;

public sealed record InvitationContextResponseDto(string MaskedEmail, string EmployeeName,
    string OrganizationName, DateTimeOffset ExpiresAt)
{
    internal static InvitationContextResponseDto From(InvitationContext value) => new(
        value.MaskedEmail, value.EmployeeName, value.OrganizationName, value.ExpiresAt);
}

public sealed record AcceptEmployeeInvitationRequestDto(string? Token, string? Password);
public sealed record AcceptEmployeeInvitationResponseDto(bool Accepted);
