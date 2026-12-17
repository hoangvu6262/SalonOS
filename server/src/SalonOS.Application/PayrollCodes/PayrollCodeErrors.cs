using SalonOS.Application.Common;

namespace SalonOS.Application.PayrollCodes;

public static class PayrollCodeErrors
{
    public const string Invalid = "payroll_codes.invalid";
    public const string InvalidEmploymentType = "payroll_codes.invalid_employment_type";
    public const string InvalidCommissionMode = "payroll_codes.invalid_commission_mode";
    public const string InvalidExpectedVersion = "payroll_codes.invalid_expected_version";
    public const string DescriptionRequired = "payroll_codes.description_required";
    public const string RateRequired = "payroll_codes.rate_required";

    public static readonly ApplicationError DuplicateCode = new(
        "payroll_codes.duplicate_code", "A payroll code with this name already exists.", ErrorKind.Conflict,
        new Dictionary<string, string[]> { ["code"] = ["payroll_codes.duplicate_code"] });
    public static readonly ApplicationError NotFound =
        new("payroll_codes.not_found", "The payroll code was not found.", ErrorKind.NotFound);
    public static readonly ApplicationError StaleVersion =
        new("payroll_codes.stale_version", "The payroll code has changed.", ErrorKind.Conflict);
    public static readonly ApplicationError Retired =
        new("payroll_codes.retired", "The payroll code is retired.", ErrorKind.Conflict);

    public static ApplicationError Validation(IReadOnlyDictionary<string, string[]> fields) =>
        new(Invalid, "Check the payroll code fields.", ErrorKind.Validation, fields);

    public static ApplicationError Field(string field, string code) =>
        Validation(new Dictionary<string, string[]> { [field] = [code] });
}
