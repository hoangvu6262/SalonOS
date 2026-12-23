using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SalonOS.Infrastructure.Persistence;
using SalonOS.Domain.Authorization;
using SalonOS.Infrastructure.Tests.Authorization;
using Xunit;

namespace SalonOS.Infrastructure.Tests.Availability;

public sealed class ScheduleApiTests
{
    [PostgresFact]
    public async Task RejectsForeignSchedule()
    {
        await using var s = await AuthorizationScenario.CreateAsync();
        await using var other = await AuthorizationScenario.CreateAsync();
        var root = $"/api/v1/organizations/{s.OrganizationId}/branches";
        var response = await s.AdminClient.GetAsync($"{root}/{other.BranchAId}/availability/schedule?weekOf=2026-12-21");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        (await s.AdminClient.GetAsync($"{root}/{s.BranchAId}/availability/schedule?weekOf=2026-12-21")).EnsureSuccessStatusCode();
    }

    [PostgresFact]
    public async Task OwnAccessUsesMembershipAndDisabledFeaturesBlockReadsAndWrites()
    {
        await using var s = await AuthorizationScenario.CreateAsync();
        await using var scope = s.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SalonOSDbContext>();
        var member = await db.OrganizationMembers.SingleAsync(x => x.OrganizationId == s.OrganizationId && x.AccountId == s.MemberAccountId);
        var coworker = await s.AddDirectoryMemberAsync(true);
        var mine = Guid.NewGuid();
        var other = Guid.NewGuid();
        var org = s.OrganizationId;
        var start = new DateOnly(2025, 1, 1);
        db.Employees.AddRange(new(org, mine, member.Id, "EMP1", "Linh", "", start, null, 1),
            new(org, other, coworker.MemberId, "EMP2", "Other", "", start, null, 1));
        foreach (var employee in new[] { mine, other })
            db.EmployeeBranchAssignments.Add(new(org, Guid.NewGuid(), employee, s.BranchBId, start, null));
        await db.SaveChangesAsync();
        var path = $"/api/v1/organizations/{org}/branches/{s.BranchBId}/availability/schedule";
        var query = $"{path}?weekOf=2026-12-21&employeeId={other}";
        var body = await s.MemberClient.GetStringAsync(query);
        Assert.Contains(mine.ToString(), body);
        Assert.DoesNotContain(other.ToString(), body);
        var edit = new { week = new[] { new { weekday = 1, periods = new[] { new { start = 540, end = 720 } } } }, expectedVersion = 0 };
        Assert.Equal(HttpStatusCode.Forbidden, (await s.MemberClient.PutAsJsonAsync($"{path}/{other}", edit)).StatusCode);
        await db.OrganizationFeatures.Where(f => f.OrganizationId == org && f.FeatureCode == FeatureCodes.Availability)
            .ExecuteUpdateAsync(u => u.SetProperty(f => f.IsEnabled, false));
        Assert.Equal(HttpStatusCode.Forbidden, (await s.MemberClient.GetAsync(query)).StatusCode);
        Assert.Empty(await db.EmployeeWorkingHours.Where(x => x.OrganizationId == org).ToListAsync());
    }
}
