using SalonOS.Application.Common;

namespace SalonOS.Application.Employees.Invitations;

public static class EmployeeInvitationErrors
{
    public static readonly ApplicationError Invalid = new(
        "employee_invitations.invalid", "The invitation is invalid or has expired.", ErrorKind.NotFound);
    public static readonly ApplicationError PasswordInvalid = new(
        "employee_invitations.password_invalid", "The password does not meet the requirements.",
        ErrorKind.Validation, new Dictionary<string, string[]> { ["password"] = ["authentication.password_invalid"] });
}
