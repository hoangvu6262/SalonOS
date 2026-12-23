using SalonOS.Domain.Services;
using Xunit;

namespace SalonOS.Application.Tests.Services;

public sealed class VisitTimingTests
{
    [Fact]
    public void CalculatesOneVisit()
    {
        OfferingTime[] lines = [new(60, null, 10), new(20, 30, 15)];
        Assert.Equal(new VisitTiming(90, 15), VisitTiming.Calculate(lines, null, 20, 25));
        Assert.Equal(new VisitTiming(75, 15), VisitTiming.Calculate(lines, 75, 20, 25));
        Assert.Equal(new VisitTiming(60, 0), VisitTiming.Calculate([new(60, null, 0)], null, 15, 20));
        Assert.Null(VisitTiming.Calculate([lines[0], new(null, null, null)], null, null, 0));
    }

    [Fact]
    public void InheritsOnlyMissingOverrides()
    {
        OfferingTime[] lines = [new(30, null, null)];
        Assert.Equal(new VisitTiming(30, 10), VisitTiming.Calculate(lines, null, null, 10));
        Assert.Equal(new VisitTiming(30, 0), VisitTiming.Calculate(lines, null, 0, 10));
        Assert.Throws<ArgumentException>(() => VisitTiming.Calculate([], null, null, 0));
    }
}
