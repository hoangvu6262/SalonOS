namespace SalonOS.Domain.Employees;

public static class EmployeeCode
{
    public static string Format(long sequence)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sequence);
        return $"EMP-{sequence:D6}";
    }
}
