namespace SalonOS.Domain.CompletedWork;

public sealed record WorkTotals(decimal Paid, decimal SampleGross);

public static class WorkAmounts
{
    public const string Pattern = @"\A(?:0|[1-9][0-9]{0,14})(?:\.[0-9]{1,4})?\z";
    private const decimal MaxInput = 999999999999999.9999m;
    private const int Scale = 4;

    public static string Format(decimal value) => value.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture);

    private static bool Valid(decimal value) =>
        value is >= 0 and <= MaxInput && decimal.Round(value, Scale) == value;

    public static WorkTotals? Calculate(IReadOnlyList<decimal> lines, decimal points, decimal discount)
    {
        if (!Valid(points) || !Valid(discount) || lines.Any(x => x <= 0 || !Valid(x))) return null;
        var paid = lines.Sum();
        return paid + points > 0 ? new WorkTotals(paid, paid + points) : null;
    }
}
