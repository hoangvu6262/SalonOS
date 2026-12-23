using SalonOS.Domain.Availability;
using SalonOS.Application.Availability.CheckVisit;
using Xunit;

namespace SalonOS.Application.Tests.Availability;

public sealed class CheckVisitTests
{
    [Fact]
    public void CannotSplitServicesAcrossEmployees()
    {
        var gel = Guid.NewGuid();
        var art = Guid.NewGuid();
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        VisitStaff[] staff = [new(a, [gel], [new(540, 720)], null), new(b, [art], [new(540, 720)], null)];
        var window = VisitEligibility.Window(new DateTime(2026, 12, 23, 9, 0, 0), TimeZoneInfo.Utc, new(90, 15));
        Assert.Empty(VisitQuery.Eligible(staff, [gel, art], null, window, TimeZoneInfo.Utc));
        Assert.Empty(VisitQuery.Eligible(staff, [art], a, window, TimeZoneInfo.Utc));
        Assert.Equal(new[] { b }, VisitQuery.Eligible(staff, [art], null, window, TimeZoneInfo.Utc));
    }
}
