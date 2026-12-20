using SalonOS.Application.Abstractions.Employees;

namespace SalonOS.Api.Contracts.Employees;

public sealed record InvitationContextResponse(string MaskedEmail, string EmployeeName,
    string OrganizationName, DateTimeOffset ExpiresAt)
{
    internal static InvitationContextResponse From(InvitationContext value) => new(
        value.MaskedEmail, value.EmployeeName, value.OrganizationName, value.ExpiresAt);
}

public sealed record AcceptEmployeeInvitationRequest(string? Token, string? Password);
public sealed record AcceptEmployeeInvitationResponse(bool Accepted);
