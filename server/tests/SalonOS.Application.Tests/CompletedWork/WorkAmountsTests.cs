using SalonOS.Domain.CompletedWork;
using Xunit;

namespace SalonOS.Application.Tests.CompletedWork;

public sealed class WorkAmountsTests
{
    [Fact]
    public void SplitAndPointsOnlyPreserveGross()
    {
        Assert.Equal(new WorkTotals(7000m, 8000m), WorkAmounts.Calculate([3000m, 4000m], 1000m, 500m));
        Assert.Equal(new WorkTotals(0m, 5000m), WorkAmounts.Calculate([], 5000m, 0m));
        Assert.Equal(new WorkTotals(0.3m, 0.3m), WorkAmounts.Calculate([0.1m, 0.2m], 0m, 0m));
    }

    [Fact]
    public void RejectsInvalidAmounts()
    {
        Assert.Null(WorkAmounts.Calculate([], 0m, 20m));
        Assert.Null(WorkAmounts.Calculate([0m], 1m, 0m));
        Assert.Null(WorkAmounts.Calculate([-1m], 2m, 0m));
        Assert.Null(WorkAmounts.Calculate([1m], -1m, 0m));
        Assert.Null(WorkAmounts.Calculate([1m], 0m, -1m));
        Assert.Null(WorkAmounts.Calculate([1.00001m], 0m, 0m));
        Assert.Null(WorkAmounts.Calculate([1000000000000000m], 0m, 0m));
    }
}
