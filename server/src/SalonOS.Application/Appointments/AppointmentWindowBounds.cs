using SalonOS.Application.Common;
using SalonOS.Domain.Appointments;

namespace SalonOS.Application.Appointments;

internal static class AppointmentWindowBounds
{
    public const int MaxCalendarDays = 62;
    public const int MaxListDays = 366;
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    public static OperationResult<(DateTimeOffset StartUtc, DateTimeOffset EndUtc)> Resolve(
        DateOnly fromDate,
        DateOnly toDate,
        TimeZoneInfo zone,
        int maxDays)
    {
        if (fromDate > toDate)
            return OperationResult<(DateTimeOffset, DateTimeOffset)>.Failure(AppointmentErrors.InvalidDateRange);

        if (toDate.DayNumber - fromDate.DayNumber + 1 > maxDays)
            return OperationResult<(DateTimeOffset, DateTimeOffset)>.Failure(AppointmentErrors.DateRangeTooLarge);

        var startUtc = ToUtcMidnight(fromDate, zone);
        var endUtc = ToUtcMidnight(toDate.AddDays(1), zone);
        return OperationResult<(DateTimeOffset, DateTimeOffset)>.Success((startUtc, endUtc));
    }

    public static OperationResult<string[]?> NormalizeStatuses(string[]? statuses)
    {
        if (statuses is null || statuses.Length == 0)
            return OperationResult<string[]?>.Success(null);

        var normalized = new List<string>(statuses.Length);
        foreach (var raw in statuses)
        {
            var value = raw?.Trim();
            if (string.IsNullOrEmpty(value))
                continue;
            if (!AppointmentStatus.IsKnown(value))
                return OperationResult<string[]?>.Failure(AppointmentErrors.Validation("status", "Invalid appointment status."));
            if (!normalized.Contains(value, StringComparer.Ordinal))
                normalized.Add(value);
        }

        return OperationResult<string[]?>.Success(normalized.Count == 0 ? null : normalized.ToArray());
    }

    private static DateTimeOffset ToUtcMidnight(DateOnly date, TimeZoneInfo zone)
    {
        var local = DateTime.SpecifyKind(date.ToDateTime(TimeOnly.MinValue), DateTimeKind.Unspecified);
        while (zone.IsInvalidTime(local))
            local = local.AddMinutes(1);

        var offset = zone.IsAmbiguousTime(local)
            ? zone.GetAmbiguousTimeOffsets(local).Max()
            : zone.GetUtcOffset(local);
        return new DateTimeOffset(local, offset).ToUniversalTime();
    }
}
