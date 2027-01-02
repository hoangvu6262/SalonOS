using SalonOS.Domain.Availability;
using SalonOS.Application.Availability.CheckVisit;
using Xunit;

namespace SalonOS.Application.Tests.Availability;

public sealed class CheckVisitTests
{
    private sealed class OvernightReader(Guid employee, WorkingPeriod[]? replacement) : IVisitReader
    {
        public Task<VisitData?> LoadAsync(VisitInput input, CancellationToken ct)
        {
            VisitStaff staff = input.LocalStart.Day == 1
                ? new(employee, input.ServiceIds, [new(1380, 1440)], null)
                : new(employee, input.ServiceIds, [new(0, 30)], replacement);
            return Task.FromResult<VisitData?>(new(TimeZoneInfo.Utc, [new(60, null, 10)], null, 0, [staff]));
        }
    }

    [Fact]
    public async Task OvernightWorkRequiresTheSameEmployeeWithContinuousEffectiveHours()
    {
        var employee = Guid.NewGuid();
        var visit = new VisitInput(Guid.NewGuid(), Guid.NewGuid(), new(2027, 1, 1, 23, 30, 0), [Guid.NewGuid()], employee);
        async Task<Guid[]> Eligible(WorkingPeriod[]? replacement)
        {
            var query = new VisitQuery(new OvernightReader(employee, replacement));
            var result = await query.CheckAsync(visit, null, default);
            Assert.True(result.IsSuccess);
            return result.Value!.EmployeeIds;
        }

        Assert.Equal(employee, Assert.Single(await Eligible(null)));
        Assert.Empty(await Eligible([]));
        Assert.Empty(await Eligible([new(1, 30)]));
        Assert.Empty(await Eligible([new(0, 29)]));
    }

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
