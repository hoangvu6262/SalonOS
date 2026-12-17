using SalonOS.Domain.PayrollCodes;
using Xunit;

namespace SalonOS.Application.Tests.PayrollCodes;

public sealed class PayrollRateTermsTests
{
    private static readonly PayrollRateTerms FullTime = new(
        new DateOnly(2027, 1, 1), "JPY", 240000m, null, 1500m, CommissionMode.None, null);

    [Fact]
    public void AcceptsMatchingBasesAndZeroAmounts()
    {
        Assert.Empty(FullTime.Validate(EmploymentType.FullTime));
        var partTime = FullTime with { MonthlyAmount = null, HourlyAmount = 0m, CommissionMode = CommissionMode.Percent, CommissionValue = 100m };
        Assert.Empty(partTime.Validate(EmploymentType.PartTime));
    }

    [Fact]
    public void RejectsWrongBaseAndInvalidAmounts()
    {
        var terms = FullTime with { HourlyAmount = 10m, OvertimeAmountPerHour = -1m, MonthlyAmount = 0.00001m };
        var errors = terms.Validate(EmploymentType.FullTime);
        Assert.Contains("hourlyAmount", errors.Keys);
        Assert.Contains("monthlyAmount", errors.Keys);
        Assert.Contains("overtimeAmountPerHour", errors.Keys);
    }

    [Fact]
    public void ValidatesDateCurrencyAndCommissionCombination()
    {
        Assert.Contains("effectiveFrom", (FullTime with { EffectiveFrom = default }).Validate(EmploymentType.FullTime).Keys);
        Assert.Contains("currency", (FullTime with { Currency = "J1Y" }).Validate(EmploymentType.FullTime).Keys);
        Assert.Contains("commissionValue", (FullTime with { CommissionValue = 1m }).Validate(EmploymentType.FullTime).Keys);
        Assert.Contains("commissionValue", (FullTime with { CommissionMode = CommissionMode.Fixed }).Validate(EmploymentType.FullTime).Keys);
        Assert.Contains("commissionValue", (FullTime with { CommissionMode = CommissionMode.Percent, CommissionValue = 101m }).Validate(EmploymentType.FullTime).Keys);
    }

    [Fact]
    public void RequiresNonblankCodeAndAllowsWhitespaceAroundValidCode()
    {
        Assert.Contains("code", PayrollCodeDefinition.Validate(" ", "").Keys);
        Assert.Empty(PayrollCodeDefinition.Validate("  FT-NAIL  ", " "));
    }
}
