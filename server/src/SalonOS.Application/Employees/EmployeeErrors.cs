using SalonOS.Application.Common;

namespace SalonOS.Application.Employees;

public static class EmployeeErrors
{
    public static readonly ApplicationError NotFound =
        new("employees.not_found", "The employee was not found.", ErrorKind.NotFound);
    public static readonly ApplicationError DuplicateEmail =
        new("employees.duplicate_email", "The email is already in use.", ErrorKind.Conflict,
            new Dictionary<string, string[]> { ["email"] = ["employees.duplicate_email"] });
    public static readonly ApplicationError InvalidBranch =
        Field("branches", "employees.invalid_branch");
    public static readonly ApplicationError InvalidPayrollRevision =
        Field("compensation.revisionId", "employees.invalid_payroll_revision");
    public static readonly ApplicationError InactivePayrollCode =
        Field("compensation.payrollCodeId", "employees.inactive_payroll_code");
    public static readonly ApplicationError StaleVersion =
        new("employees.stale_version", "The employee has changed.", ErrorKind.Conflict);
    public static readonly ApplicationError Overlap =
        new("employees.assignment_overlap", "The assignment overlaps an existing period.", ErrorKind.Conflict);

    public static ApplicationError Validation(IReadOnlyDictionary<string, string[]> fields) =>
        new("employees.invalid", "Check the employee fields.", ErrorKind.Validation, fields);
    public static ApplicationError Field(string field, string code) =>
        Validation(new Dictionary<string, string[]> { [field] = [code] });
}
