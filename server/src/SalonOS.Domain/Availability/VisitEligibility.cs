using SalonOS.Domain.Services;

namespace SalonOS.Domain.Availability;

public sealed record VisitWindow(DateTimeOffset StartUtc, DateTimeOffset ServiceEndUtc,
    DateTimeOffset CleanupEndUtc);
public static class VisitEligibility
{
    private static DateTimeOffset Utc(DateTime local, TimeZoneInfo zone)
    {
        if (local.Kind != DateTimeKind.Unspecified || local.Ticks % TimeSpan.TicksPerMinute != 0 ||
            zone.IsInvalidTime(local) || zone.IsAmbiguousTime(local))
            throw new ArgumentException(nameof(local));
        return new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(local, zone));
    }

    public static VisitWindow Window(DateTime local, TimeZoneInfo zone, VisitTiming timing)
    {
        var start = Utc(local, zone);
        var end = start.AddMinutes(timing.Minutes);
        return new(start, end, end.AddMinutes(timing.BufferMinutes));
    }

    public static bool Fits(VisitWindow visit, IEnumerable<WorkingPeriod> periods, TimeZoneInfo zone)
    {
        var day = TimeZoneInfo.ConvertTime(visit.StartUtc, zone).Date;
        var cursor = visit.StartUtc;
        foreach (var period in periods.OrderBy(p => p.Start))
        {
            var end = Utc(day.AddMinutes(period.End), zone);
            if (end <= cursor) continue;
            if (Utc(day.AddMinutes(period.Start), zone) > cursor) return false;
            if (end >= visit.ServiceEndUtc) return true;
            cursor = end;
        }
        return false;
    }
}
