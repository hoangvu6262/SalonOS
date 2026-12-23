using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using SalonOS.Infrastructure.Persistence;
using SalonOS.Infrastructure.Tests.Authorization;
using Xunit;

namespace SalonOS.Infrastructure.Tests.Availability;

public sealed class VisitApiTests
{
    [PostgresFact]
    public async Task VisitUsesStaffQualificationsAndExceptionInsteadOfWeeklyHours()
    {
        await using var s = await AuthorizationScenario.CreateAsync();
        await using var scope = s.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SalonOSDbContext>();
        var member = await s.AddDirectoryMemberAsync(true);
        var org = s.OrganizationId;
        var branch = s.BranchAId;
        var employee = Guid.NewGuid();
        db.Employees.Add(new(org, employee, member.MemberId, "EMP", "Linh", "", new(2025, 1, 1), null, 1));
        db.EmployeeBranchAssignments.Add(new(org, Guid.NewGuid(), employee, branch, new(2025, 1, 1), null));
        await db.SaveChangesAsync();
        await db.Branches.Where(b => b.OrganizationId == org && b.Id == branch)
            .ExecuteUpdateAsync(u => u.SetProperty(b => b.TimeZone, "Asia/Tokyo"));
        var root = $"/api/v1/organizations/{org}";
        var services = root + "/services";
        var availability = $"{root}/branches/{branch}/availability";
        var schedule = $"{availability}/schedule/{employee}";
        var client = s.AdminClient;
        var ids = new List<Guid>();
        foreach (var duration in new[] { 60, 30 })
        {
            var created = await client.PostAsJsonAsync(services, new { code = $"G{duration}", name = "Gel",
                defaultMinutes = duration, isActive = true });
            created.EnsureSuccessStatusCode();
            var service = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data").GetProperty("id").GetGuid();
            ids.Add(service);
            (await client.PutAsJsonAsync($"{services}/{service}/branches/{branch}", new
            {
                enabled = true, employeeIds = new[] { employee }, bufferMinutes = duration == 60 ? 10 : 15, expectedVersion = 0
            })).EnsureSuccessStatusCode();
        }
        var weekly = new { week = new[] { new { weekday = 5, periods = new[] { new { start = 540, end = 720 },
            new { start = 780, end = 1080 } } } }, expectedVersion = 0 };
        var saves = await Task.WhenAll(client.PutAsJsonAsync(schedule, weekly), client.PutAsJsonAsync(schedule, weekly));
        Assert.Single(saves, r => r.StatusCode == HttpStatusCode.Conflict);
        Assert.Single(saves, r => r.IsSuccessStatusCode);
        async Task<JsonElement> Check(string time)
        {
            var response = await client.PostAsJsonAsync(availability + "/check",
                new { localStart = "2027-01-01T" + time, serviceIds = ids, durationMinutes = 1 });
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data");
        }
        var visit = await Check("10:30:00");
        Assert.Equal(employee, visit.GetProperty("employeeIds")[0].GetGuid());
        Assert.Equal(new DateTimeOffset(2027, 1, 1, 3, 15, 0, TimeSpan.Zero),
            visit.GetProperty("window").GetProperty("cleanupEndUtc").GetDateTimeOffset());
        Assert.Equal(0, (await Check("11:00:00")).GetProperty("employeeIds").GetArrayLength());
        foreach (var remove in new[] { false, true })
        {
            (await client.PutAsJsonAsync(schedule, new { expectedVersion = remove ? 2 : 1, week = Array.Empty<object>(),
                exception = new { day = "2027-01-01", dayOff = !remove, remove, periods = Array.Empty<object>() } })).EnsureSuccessStatusCode();
            Assert.Equal(remove ? 1 : 0, (await Check("10:30:00")).GetProperty("employeeIds").GetArrayLength());
        }
        var replacement = new { expectedVersion = 3, week = Array.Empty<object>(),
            exception = new { day = "2027-01-01", dayOff = false, remove = false,
                periods = new[] { new { start = 660, end = 780 } } } };
        (await client.PutAsJsonAsync(schedule, replacement)).EnsureSuccessStatusCode();
        Assert.Equal(0, (await Check("10:30:00")).GetProperty("employeeIds").GetArrayLength());
        Assert.Equal(1, (await Check("11:00:00")).GetProperty("employeeIds").GetArrayLength());
        await db.EmployeeBranchAssignments.Where(x => x.OrganizationId == org && x.EmployeeId == employee)
            .ExecuteUpdateAsync(u => u.SetProperty(b => b.EffectiveTo, new DateOnly(2026, 12, 31)));
        Assert.Equal(0, (await Check("11:00:00")).GetProperty("employeeIds").GetArrayLength());
        Assert.Equal(HttpStatusCode.Forbidden, (await s.MemberClient.PostAsJsonAsync(services,
            new { code = "X", name = "Denied", isActive = true })).StatusCode);
    }
}
