using SalonOS.Domain.Employees;
using Xunit;

namespace SalonOS.Application.Tests.Employees;

public sealed class EmployeeDomainTests
{
    [Theory]
    [InlineData(1, "EMP-000001")]
    [InlineData(42, "EMP-000042")]
    [InlineData(1_000_000, "EMP-1000000")]
    public void FormatsOrganizationSequence(long value, string expected) =>
        Assert.Equal(expected, EmployeeCode.Format(value));

    [Fact]
    public void InclusivePeriodsOverlapAtSharedEndDate()
    {
        var left = new EffectivePeriod(new(2027, 1, 1), new(2027, 1, 31));
        var right = new EffectivePeriod(new(2027, 1, 31), null);

        Assert.True(left.Overlaps(right));
    }

    [Fact]
    public void AdjacentPeriodsDoNotOverlap()
    {
        var left = new EffectivePeriod(new(2027, 1, 1), new(2027, 1, 31));
        var right = new EffectivePeriod(new(2027, 2, 1), null);

        Assert.False(left.Overlaps(right));
    }

    [Fact]
    public void RejectsTerminationBeforeStart()
    {
        var errors = EmployeeDefinition.Validate(
            "Nguyen An", "+84901234567", new(2027, 2, 1), new(2027, 1, 31));

        Assert.Contains("terminationDate", errors);
    }
}
