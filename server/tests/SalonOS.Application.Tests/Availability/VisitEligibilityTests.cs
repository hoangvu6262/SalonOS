using SalonOS.Domain.Availability;
using Xunit;
using SalonOS.Domain.Services;

namespace SalonOS.Application.Tests.Availability;

public sealed class VisitEligibilityTests
{
    [Theory]
    [InlineData(9, 0, true)]
    [InlineData(10, 30, true)]
    [InlineData(11, 0, false)]
    [InlineData(12, 30, false)]
    [InlineData(16, 30, true)]
    [InlineData(17, 0, false)]
    public void RequiresContinuousServiceOnly(int hour, int minute, bool eligible)
    {
        var start = new DateTime(2026, 12, 23, hour, minute, 0, DateTimeKind.Unspecified);
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Tokyo");
        var window = VisitEligibility.Window(start, zone, new VisitTiming(90, 15));
        WorkingPeriod[] periods = [new(540, 720), new(780, 1080)];
        Assert.Equal(eligible, VisitEligibility.Fits(window, periods, zone));
        Assert.Equal(TimeSpan.FromMinutes(105), window.CleanupEndUtc - window.StartUtc);
        Assert.False(VisitEligibility.Fits(window, [], zone));
    }

    [Theory]
    [InlineData(3, 8, 2)]
    [InlineData(11, 1, 1)]
    public void RejectsNonexistentOrRepeatedHours(int month, int day, int hour)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
        Assert.Throws<ArgumentException>(() => VisitEligibility.Window(new(2026, month, day, hour, 15, 0), zone, new(60, 0)));
    }

    [Fact]
    public void AllowsAdjacentShiftsAndCleanupAfterMidnight()
    {
        var zone = TimeZoneInfo.Utc;
        var visit = VisitEligibility.Window(new(2026, 12, 31, 23, 0, 0), zone, new(60, 10));
        Assert.True(VisitEligibility.Fits(visit, [new(1380, 1410), new(1410, 1440)], zone));
        Assert.False(WorkingPeriod.Valid([new(5, 30), new(10, 20)]));
        Assert.Equal(2027, visit.CleanupEndUtc.Year);
    }
}
