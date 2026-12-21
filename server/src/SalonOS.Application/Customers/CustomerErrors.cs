using SalonOS.Application.Common;

namespace SalonOS.Application.Customers;

public static class CustomerErrors
{
    public static readonly ApplicationError Conflict = new("customers.conflict", "Contact requires review.", ErrorKind.Conflict);
    public const string InvalidEmployees = "customers.invalid_employees";
    public const string InvalidSource = "customers.invalid_source";
    public static ApplicationError Validation(Dictionary<string, string[]> fields) =>
        new("customers.validation", "Invalid customer.", ErrorKind.Validation, fields);
}
