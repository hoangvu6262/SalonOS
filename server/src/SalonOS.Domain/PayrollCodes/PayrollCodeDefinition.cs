namespace SalonOS.Domain.PayrollCodes;

public enum EmploymentType { FullTime, PartTime }
public enum CommissionMode { None, Fixed, Percent }

public static class PayrollCodeDefinition
{
    public const int CodeLimit = 64;
    public const int DescriptionLimit = 512;

    public static Dictionary<string, string[]> Validate(string code, string description)
    {
        var errors = ValidateDescription(description);
        if (string.IsNullOrWhiteSpace(code))
            errors["code"] = ["payroll_codes.code_required"];
        else if (code.Trim().Length > CodeLimit)
            errors["code"] = ["payroll_codes.code_length"];
        return errors;
    }

    public static Dictionary<string, string[]> ValidateDescription(string description)
    {
        var errors = new Dictionary<string, string[]>();
        if (description.Trim().Length > DescriptionLimit)
            errors["description"] = ["payroll_codes.description_length"];
        return errors;
    }
}
