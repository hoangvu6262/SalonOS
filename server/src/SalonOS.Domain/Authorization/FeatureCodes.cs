using System.Collections.Frozen;

namespace SalonOS.Domain.Authorization;

public static class FeatureCodes
{
    public const string AppointmentsTasks = "appointments_tasks";
    public const string Timekeeping = "timekeeping";
    public const string Payroll = "payroll";
    public const string Customers = "customers";
    public const string Expenses = "expenses";
    public const string Employees = "employees";
    public const string Catalogs = "catalogs";
    public const string Statistics = "statistics";
    public const string Services = "services";
    public const string Availability = "availability";
    public const string Gmail = "gmail";
    public const string Notifications = "notifications";
    public const string Administration = "administration";

    public static readonly FrozenSet<string> All = new[]
    {
        AppointmentsTasks, Timekeeping, Payroll, Customers, Expenses, Employees,
        Catalogs, Services, Availability, Statistics, Gmail, Notifications, Administration
    }.ToFrozenSet(StringComparer.Ordinal);

    public static readonly FrozenSet<string> AllToggleable = All
        .Where(code => code != Administration)
        .ToFrozenSet(StringComparer.Ordinal);
}
