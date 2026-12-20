namespace SalonOS.Domain.Employees;

public static class EmployeeDefinition
{
    public const int NameMaxLength = 160;
    public const int PhoneMaxLength = 40;

    public static Dictionary<string, string[]> Validate(
        string fullName, string phone, DateOnly startDate, DateOnly? terminationDate)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(fullName))
            errors["fullName"] = ["employees.full_name_required"];
        else if (fullName.Trim().Length > NameMaxLength)
            errors["fullName"] = ["employees.full_name_length"];
        if (phone.Trim().Length > PhoneMaxLength)
            errors["phone"] = ["employees.phone_length"];
        if (terminationDate < startDate)
            errors["terminationDate"] = ["employees.termination_before_start"];
        return errors;
    }
}
