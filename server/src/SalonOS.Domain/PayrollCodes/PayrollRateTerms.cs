namespace SalonOS.Domain.PayrollCodes;

public sealed record PayrollRateTerms(
    DateOnly EffectiveFrom,
    string Currency,
    decimal? MonthlyAmount,
    decimal? HourlyAmount,
    decimal? OvertimeAmountPerHour,
    CommissionMode CommissionMode,
    decimal? CommissionValue)
{
    public const int AmountScale = 4;
    public const int AmountPrecision = 19;
    public const int CurrencyLength = 3;
    public const decimal MaximumAmount = 999_999_999_999_999.9999m;
    public const decimal MaximumPercent = 100m;

    public Dictionary<string, string[]> Validate(EmploymentType employmentType)
    {
        var errors = new Dictionary<string, string[]>();
        if (EffectiveFrom == default)
            errors["effectiveFrom"] = ["payroll_codes.date_required"];
        if (Currency.Length != CurrencyLength || Currency.Any(c => !char.IsAsciiLetterUpper(c)))
            errors["currency"] = ["payroll_codes.invalid_currency"];

        ValidateBase(errors, "monthlyAmount", MonthlyAmount, employmentType == EmploymentType.FullTime);
        ValidateBase(errors, "hourlyAmount", HourlyAmount, employmentType == EmploymentType.PartTime);
        ValidateAmount(errors, "overtimeAmountPerHour", OvertimeAmountPerHour);

        if (CommissionMode == CommissionMode.None && CommissionValue is not null)
            errors["commissionValue"] = ["payroll_codes.amount_not_applicable"];
        else if (CommissionMode != CommissionMode.None && CommissionValue is null)
            errors["commissionValue"] = ["payroll_codes.amount_required"];
        else if (CommissionMode == CommissionMode.Percent && CommissionValue > MaximumPercent)
            errors["commissionValue"] = ["payroll_codes.invalid_percent"];
        else
            ValidateAmount(errors, "commissionValue", CommissionValue);

        return errors;
    }

    private static void ValidateBase(Dictionary<string, string[]> errors, string field, decimal? value, bool required)
    {
        if (required && value is null)
            errors[field] = ["payroll_codes.amount_required"];
        else if (!required && value is not null)
            errors[field] = ["payroll_codes.amount_not_applicable"];
        else
            ValidateAmount(errors, field, value);
    }

    private static void ValidateAmount(Dictionary<string, string[]> errors, string field, decimal? amount)
    {
        if (amount is decimal value && (value < 0 || value > MaximumAmount || decimal.Round(value, AmountScale) != value))
            errors[field] = ["payroll_codes.invalid_amount"];
    }
}
