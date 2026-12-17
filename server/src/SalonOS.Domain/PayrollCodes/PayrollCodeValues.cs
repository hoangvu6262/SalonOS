namespace SalonOS.Domain.PayrollCodes;

public static class PayrollCodeValues
{
    public const string FullTime = "full_time";
    public const string PartTime = "part_time";
    public const string None = "none";
    public const string Fixed = "fixed";
    public const string Percent = "percent";

    public static EmploymentType? ParseEmploymentType(string? value) => value switch
    {
        FullTime => EmploymentType.FullTime,
        PartTime => EmploymentType.PartTime,
        _ => null
    };

    public static CommissionMode? ParseCommissionMode(string? value) => value switch
    {
        None => CommissionMode.None,
        Fixed => CommissionMode.Fixed,
        Percent => CommissionMode.Percent,
        _ => null
    };

    public static string Format(EmploymentType value) => value switch
    {
        EmploymentType.FullTime => FullTime,
        EmploymentType.PartTime => PartTime,
        _ => throw new ArgumentOutOfRangeException(nameof(value))
    };

    public static string Format(CommissionMode value) => value switch
    {
        CommissionMode.None => None,
        CommissionMode.Fixed => Fixed,
        CommissionMode.Percent => Percent,
        _ => throw new ArgumentOutOfRangeException(nameof(value))
    };
}
