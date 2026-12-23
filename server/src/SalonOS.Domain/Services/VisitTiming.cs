namespace SalonOS.Domain.Services;

public sealed record OfferingTime(int? DefaultMinutes, int? BranchMinutes, int? BufferMinutes);
public sealed record VisitTiming(int Minutes, int BufferMinutes)
{
    public static VisitTiming? Calculate(IReadOnlyList<OfferingTime> lines, int? emailMinutes,
        int? branchBuffer, int organizationBuffer)
    {
        if (lines.Count == 0 || emailMinutes is <= 0) throw new ArgumentException(nameof(lines));
        var duration = emailMinutes ?? 0;
        var cleanup = 0;
        foreach (var line in lines)
        {
            var buffer = line.BufferMinutes ?? branchBuffer ?? organizationBuffer;
            if (buffer < 0) throw new ArgumentOutOfRangeException(nameof(branchBuffer));
            cleanup = Math.Max(cleanup, buffer);
            if (emailMinutes.HasValue) continue;
            if ((line.BranchMinutes ?? line.DefaultMinutes) is not int minutes) return null;
            if (minutes <= 0) throw new ArgumentOutOfRangeException(nameof(lines));
            duration = checked(duration + minutes);
        }
        return new(duration, cleanup);
    }
}
