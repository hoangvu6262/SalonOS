namespace SalonOS.Domain.Availability;

public readonly record struct WorkingPeriod(int Start, int End)
{
    public const int MinutesPerDay = (int)(TimeSpan.TicksPerDay / TimeSpan.TicksPerMinute);
    public static bool Valid(IEnumerable<WorkingPeriod> periods)
    {
        var previous = 0;
        foreach (var p in periods.OrderBy(p => p.Start))
        {
            if (p.Start < previous || p.End <= p.Start || p.End > MinutesPerDay) return false;
            previous = p.End;
        }
        return true;
    }
}
