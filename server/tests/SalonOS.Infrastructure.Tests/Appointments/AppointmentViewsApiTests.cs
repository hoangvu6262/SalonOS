using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SalonOS.Application.Appointments;
using SalonOS.Domain.Appointments;
using SalonOS.Domain.Authorization;
using SalonOS.Infrastructure.Persistence;
using SalonOS.Infrastructure.Tests.Authorization;
using Xunit;

namespace SalonOS.Infrastructure.Tests.Appointments;

public sealed class AppointmentViewsApiTests
{
    private static async Task<(Guid Emp1, Guid Emp2, Guid ServiceId, Guid CustomerId, string BasePath, HttpClient StaffClient)> SetupScenarioAsync(
        AuthorizationScenario s,
        string timeZone = "Asia/Tokyo")
    {
        await using var scope = s.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SalonOSDbContext>();
        var org = s.OrganizationId;
        var branch = s.BranchAId;

        var staffMemberId = await db.OrganizationMembers
            .Where(m => m.OrganizationId == org && m.AccountId == s.MemberAccountId)
            .Select(m => m.Id)
            .SingleAsync();
        var otherMember = await s.AddDirectoryMemberAsync(true);

        var emp1 = Guid.NewGuid();
        var emp2 = Guid.NewGuid();
        db.Employees.Add(new(org, emp1, staffMemberId, "EMP-1", "Linh", "", new(2025, 1, 1), null, 1));
        db.Employees.Add(new(org, emp2, otherMember.MemberId, "EMP-2", "Mai", "", new(2025, 1, 1), null, 1));
        db.EmployeeBranchAssignments.Add(new(org, Guid.NewGuid(), emp1, branch, new(2025, 1, 1), null));
        db.EmployeeBranchAssignments.Add(new(org, Guid.NewGuid(), emp2, branch, new(2025, 1, 1), null));
        await db.SaveChangesAsync();

        await db.Branches.Where(b => b.OrganizationId == org && b.Id == branch)
            .ExecuteUpdateAsync(u => u.SetProperty(b => b.TimeZone, timeZone));

        var root = $"/api/v1/organizations/{org}";
        var client = s.AdminClient;

        var roleResp = await client.PostAsJsonAsync($"{root}/roles", new
        {
            name = "ViewOwnStaff-" + Guid.NewGuid().ToString("N")[..6],
            description = "View own appointments only",
            permissionCodes = new[] { PermissionCodes.AppointmentsTasksViewOwn }
        });
        roleResp.EnsureSuccessStatusCode();
        var roleId = (await roleResp.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("data").GetProperty("id").GetGuid();

        (await client.PostAsJsonAsync($"{root}/role-assignments", new
        {
            memberId = staffMemberId,
            roleId,
            scopeType = "branch",
            branchId = branch
        })).EnsureSuccessStatusCode();

        var createdService = await client.PostAsJsonAsync($"{root}/services", new
        {
            code = "GEL-" + Guid.NewGuid().ToString("N")[..6],
            name = "Gel Nail",
            defaultMinutes = 60,
            isActive = true
        });
        createdService.EnsureSuccessStatusCode();
        var serviceId = (await createdService.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("data").GetProperty("id").GetGuid();

        (await client.PutAsJsonAsync($"{root}/services/{serviceId}/branches/{branch}", new
        {
            enabled = true,
            employeeIds = new[] { emp1, emp2 },
            bufferMinutes = 0,
            expectedVersion = 0
        })).EnsureSuccessStatusCode();

        // Friday (2027-01-01) and Saturday (2027-01-02): working 00:00-24:00 for midnight boundary tests
        (await client.PutAsJsonAsync($"{root}/branches/{branch}/availability/schedule/{emp1}", new
        {
            expectedVersion = 0,
            week = new[]
            {
                new { weekday = 5, periods = new[] { new { start = 0, end = 1440 } } },
                new { weekday = 6, periods = new[] { new { start = 0, end = 1440 } } }
            }
        })).EnsureSuccessStatusCode();

        (await client.PutAsJsonAsync($"{root}/branches/{branch}/availability/schedule/{emp2}", new
        {
            expectedVersion = 1,
            week = new[]
            {
                new { weekday = 5, periods = new[] { new { start = 540, end = 1080 } } }
            }
        })).EnsureSuccessStatusCode();

        var createdCustomer = await client.PostAsJsonAsync($"{root}/customers?branchId={branch}", new
        {
            fullName = "Aiko Tanaka",
            phone = "090-1234-5678",
            email = "aiko@example.com",
            responsibleEmployeeIds = Array.Empty<Guid>()
        });
        createdCustomer.EnsureSuccessStatusCode();
        var customerId = (await createdCustomer.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("data").GetProperty("id").GetGuid();

        return (emp1, emp2, serviceId, customerId, $"{root}/branches/{branch}/appointments", s.MemberClient);
    }

    [PostgresFact]
    public async Task ListAndCalendarMatchAcrossTokyoDateBoundaryAndPaginateDeterministically()
    {
        await using var s = await AuthorizationScenario.CreateAsync();
        var (emp1, emp2, service, customer, appointments, _) = await SetupScenarioAsync(s);
        var client = s.AdminClient;

        // 2027-01-01 10:00 JST (named emp1)
        (await client.PostAsJsonAsync(appointments, new
        {
            requestId = Guid.NewGuid(),
            customerId = customer,
            employeeId = emp1,
            localStart = "2027-01-01T10:00:00",
            serviceIds = new[] { service },
            confirm = true
        })).EnsureSuccessStatusCode();

        // 2027-01-01 11:00 JST (unassigned pending_assignment)
        (await client.PostAsJsonAsync(appointments, new
        {
            requestId = Guid.NewGuid(),
            customerId = customer,
            localStart = "2027-01-01T11:00:00",
            serviceIds = new[] { service },
            confirm = false
        })).EnsureSuccessStatusCode();

        // 2027-01-01 23:30 JST -> 2027-01-02 00:30 JST (crosses midnight in Tokyo)
        (await client.PostAsJsonAsync(appointments, new
        {
            requestId = Guid.NewGuid(),
            customerId = customer,
            employeeId = emp1,
            localStart = "2027-01-01T23:30:00",
            serviceIds = new[] { service },
            confirm = false
        })).EnsureSuccessStatusCode();

        var calResp = await client.GetAsync($"{appointments}/calendar?fromDate=2027-01-01&toDate=2027-01-01");
        calResp.EnsureSuccessStatusCode();
        var calItems = (await calResp.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("data").GetProperty("items");
        Assert.Equal(3, calItems.GetArrayLength());

        var page1Resp = await client.GetAsync($"{appointments}?fromDate=2027-01-01&toDate=2027-01-01&page=1&pageSize=2");
        page1Resp.EnsureSuccessStatusCode();
        var page1Data = (await page1Resp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data");
        Assert.Equal(3, page1Data.GetProperty("totalCount").GetInt32());
        Assert.Equal(2, page1Data.GetProperty("items").GetArrayLength());

        var page2Resp = await client.GetAsync($"{appointments}?fromDate=2027-01-01&toDate=2027-01-01&page=2&pageSize=2");
        page2Resp.EnsureSuccessStatusCode();
        var page2Items = (await page2Resp.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("data").GetProperty("items");
        Assert.Single(page2Items.EnumerateArray());
        Assert.Equal("2027-01-01T23:30", page2Items[0].GetProperty("localStart").GetString());
        Assert.Equal("2027-01-02T00:30", page2Items[0].GetProperty("localServiceEnd").GetString());

        // Next day (2027-01-02) also includes the midnight-crossing booking in both views
        var nextDayList = await client.GetFromJsonAsync<JsonElement>($"{appointments}?fromDate=2027-01-02&toDate=2027-01-02");
        var nextDayCal = await client.GetFromJsonAsync<JsonElement>($"{appointments}/calendar?fromDate=2027-01-02&toDate=2027-01-02");
        Assert.Equal(1, nextDayList.GetProperty("data").GetProperty("items").GetArrayLength());
        Assert.Equal(1, nextDayCal.GetProperty("data").GetProperty("items").GetArrayLength());

        // Unassigned queue returns only the pending_assignment booking
        var unassigned = await client.GetFromJsonAsync<JsonElement>($"{appointments}/unassigned?fromDate=2027-01-01&toDate=2027-01-02");
        var unassignedItems = unassigned.GetProperty("data");
        Assert.Equal(1, unassignedItems.GetArrayLength());
        Assert.Equal(AppointmentStatus.PendingAssignment, unassignedItems[0].GetProperty("status").GetString());
        Assert.Equal("Aiko Tanaka", unassignedItems[0].GetProperty("customerName").GetString());

        // Filtered by emp2 returns 0 in both views
        var emp2Cal = await client.GetFromJsonAsync<JsonElement>($"{appointments}/calendar?fromDate=2027-01-01&toDate=2027-01-01&employeeId={emp2}");
        var emp2List = await client.GetFromJsonAsync<JsonElement>($"{appointments}?fromDate=2027-01-01&toDate=2027-01-01&employeeId={emp2}");
        Assert.Equal(0, emp2Cal.GetProperty("data").GetProperty("items").GetArrayLength());
        Assert.Equal(0, emp2List.GetProperty("data").GetProperty("items").GetArrayLength());
    }

    [PostgresFact]
    public async Task ViewOwnEnforcesOwnScopeAndDeniesUnassignedQueue()
    {
        await using var s = await AuthorizationScenario.CreateAsync();
        var (emp1, emp2, service, customer, appointments, staffClient) = await SetupScenarioAsync(s);

        // One for emp1, one for emp2, one unassigned
        (await s.AdminClient.PostAsJsonAsync(appointments, new
        {
            requestId = Guid.NewGuid(), customerId = customer, employeeId = emp1,
            localStart = "2027-01-01T10:00:00", serviceIds = new[] { service }, confirm = true
        })).EnsureSuccessStatusCode();
        (await s.AdminClient.PostAsJsonAsync(appointments, new
        {
            requestId = Guid.NewGuid(), customerId = customer, employeeId = emp2,
            localStart = "2027-01-01T12:00:00", serviceIds = new[] { service }, confirm = true
        })).EnsureSuccessStatusCode();
        (await s.AdminClient.PostAsJsonAsync(appointments, new
        {
            requestId = Guid.NewGuid(), customerId = customer,
            localStart = "2027-01-01T14:00:00", serviceIds = new[] { service }, confirm = false
        })).EnsureSuccessStatusCode();

        // Passing forged employeeId=emp2 still returns only emp1's own appointment
        var staffList = await staffClient.GetFromJsonAsync<JsonElement>(
            $"{appointments}?fromDate=2027-01-01&toDate=2027-01-01&employeeId={emp2}");
        var items = staffList.GetProperty("data").GetProperty("items");
        Assert.Equal(1, items.GetArrayLength());
        Assert.Equal(emp1, items[0].GetProperty("employeeId").GetGuid());

        var unassignedResp = await staffClient.GetAsync($"{appointments}/unassigned");
        Assert.Equal(HttpStatusCode.Forbidden, unassignedResp.StatusCode);
    }

    [PostgresFact]
    public async Task CheckReturnsUnavailableEmployeesWithReasons()
    {
        await using var s = await AuthorizationScenario.CreateAsync();
        var (emp1, emp2, service, customer, appointments, _) = await SetupScenarioAsync(s);

        // Book emp1 at 20:00 JST (emp2 works 09:00-18:00, so emp2 is outside_working_hours; emp1 is slot_conflict)
        (await s.AdminClient.PostAsJsonAsync(appointments, new
        {
            requestId = Guid.NewGuid(), customerId = customer, employeeId = emp1,
            localStart = "2027-01-01T20:00:00", serviceIds = new[] { service }, confirm = true
        })).EnsureSuccessStatusCode();

        var checkResp = await s.AdminClient.PostAsJsonAsync($"{appointments}/check", new
        {
            localStart = "2027-01-01T20:00:00",
            serviceIds = new[] { service }
        });
        checkResp.EnsureSuccessStatusCode();
        var data = (await checkResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data");
        Assert.Equal(0, data.GetProperty("eligibleEmployees").GetArrayLength());
        var unavailable = data.GetProperty("unavailableEmployees").EnumerateArray()
            .ToDictionary(x => x.GetProperty("id").GetGuid(), x => x.GetProperty("reason").GetString());

        Assert.Equal(UnavailableEmployeeReason.SlotConflict, unavailable[emp1]);
        Assert.Equal(UnavailableEmployeeReason.OutsideWorkingHours, unavailable[emp2]);
    }
}
