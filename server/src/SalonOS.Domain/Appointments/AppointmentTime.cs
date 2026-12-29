namespace SalonOS.Domain.Appointments;

public enum AppointmentTimeError
{
    None,
    InvalidStart,
    InvalidEnd
}

public readonly record struct ResolvedDuration(int? Minutes, AppointmentTimeError Error)
{
    public bool IsValid => Error == AppointmentTimeError.None;
}

public static class AppointmentTime
{
    private static bool TryConvertToUtc(DateTime local, TimeZoneInfo zone, out DateTimeOffset utc)
    {
        if (local == default || local.Date == DateTime.MaxValue.Date ||
            local.Kind != DateTimeKind.Unspecified ||
            local.Ticks % TimeSpan.TicksPerMinute != 0 ||
            zone.IsInvalidTime(local) || zone.IsAmbiguousTime(local))
        {
            utc = default;
            return false;
        }

        utc = new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(local, zone));
        return true;
    }

    public static ResolvedDuration ResolveDurationMinutes(DateTime localStart, DateTime? localEnd, TimeZoneInfo zone)
    {
        if (!TryConvertToUtc(localStart, zone, out var startUtc))
            return new(null, AppointmentTimeError.InvalidStart);

        if (localEnd is null)
            return new(null, AppointmentTimeError.None);

        if (!TryConvertToUtc(localEnd.Value, zone, out var endUtc))
            return new(null, AppointmentTimeError.InvalidEnd);

        var span = endUtc - startUtc;
        if (span <= TimeSpan.Zero || span.TotalMinutes > int.MaxValue)
            return new(null, AppointmentTimeError.InvalidEnd);

        return new((int)span.TotalMinutes, AppointmentTimeError.None);
    }
}
