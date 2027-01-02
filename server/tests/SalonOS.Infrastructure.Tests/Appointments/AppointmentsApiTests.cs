using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SalonOS.Domain.Appointments;
using SalonOS.Infrastructure.Persistence;
using SalonOS.Infrastructure.Tests.Authorization;
using Xunit;

namespace SalonOS.Infrastructure.Tests.Appointments;

public sealed partial class AppointmentsApiTests
{
    private static async Task<(Guid EmployeeId, Guid ServiceId, Guid CustomerId, string BasePath)> SetupBranchAsync(
        AuthorizationScenario s,
        int defaultMinutes = 60,
        int? serviceBuffer = 0,
        int? branchBuffer = null,
        string timeZone = "Asia/Tokyo")
    {
        await using var scope = s.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SalonOSDbContext>();
        var org = s.OrganizationId;
        var branch = s.BranchAId;
        var member = await s.AddDirectoryMemberAsync(true);
        var employee = Guid.NewGuid();
        db.Employees.Add(new(org, employee, member.MemberId, "EMP-1", "Linh", "", new(2025, 1, 1), null, 1));
        db.EmployeeBranchAssignments.Add(new(org, Guid.NewGuid(), employee, branch, new(2025, 1, 1), null));
        await db.SaveChangesAsync();
        await db.Branches.Where(b => b.OrganizationId == org && b.Id == branch)
            .ExecuteUpdateAsync(u => u.SetProperty(b => b.TimeZone, timeZone));

        var root = $"/api/v1/organizations/{org}";
        var client = s.AdminClient;

        if (branchBuffer.HasValue)
        {
            (await client.PutAsJsonAsync($"{root}/services/buffer?branchId={branch}", new
            {
                bufferMinutes = branchBuffer.Value,
                expectedVersion = 0
            })).EnsureSuccessStatusCode();
        }

        var createdService = await client.PostAsJsonAsync($"{root}/services", new
        {
            code = "GEL-" + Guid.NewGuid().ToString("N")[..6],
            name = "Gel Nail",
            defaultMinutes,
            isActive = true
        });
        createdService.EnsureSuccessStatusCode();
        var serviceId = (await createdService.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("data").GetProperty("id").GetGuid();

        (await client.PutAsJsonAsync($"{root}/services/{serviceId}/branches/{branch}", new
        {
            enabled = true,
            employeeIds = new[] { employee },
            bufferMinutes = serviceBuffer,
            expectedVersion = 0
        })).EnsureSuccessStatusCode();

        // Friday (2027-01-01) working hours 09:00-18:00
        (await client.PutAsJsonAsync($"{root}/branches/{branch}/availability/schedule/{employee}", new
        {
            expectedVersion = branchBuffer.HasValue ? 1 : 0,
            week = new[] { new { weekday = 5, periods = new[] { new { start = 540, end = 1080 } } } }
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

        return (employee, serviceId, customerId, $"{root}/branches/{branch}/appointments");
    }

    [PostgresFact]
    public async Task ConcurrentNamedRequestsProduceOnlyOneBookingAndInvalidEndFails()
    {
        await using var s = await AuthorizationScenario.CreateAsync();
        var (employee, service, customer, appointments) = await SetupBranchAsync(s);
        var client = s.AdminClient;

        var invalidEnd = await client.PostAsJsonAsync(appointments, new
        {
            requestId = Guid.NewGuid(),
            customerId = customer,
            employeeId = employee,
            localStart = "2027-01-01T10:00:00",
            localEnd = "2027-01-01T09:30:00",
            serviceIds = new[] { service },
            confirm = false
        });
        Assert.Equal(HttpStatusCode.BadRequest, invalidEnd.StatusCode);

        var r1 = client.PostAsJsonAsync(appointments, new
        {
            requestId = Guid.NewGuid(),
            customerId = customer,
            employeeId = employee,
            localStart = "2027-01-01T10:00:00",
            serviceIds = new[] { service },
            confirm = true
        });
        var r2 = client.PostAsJsonAsync(appointments, new
        {
            requestId = Guid.NewGuid(),
            customerId = customer,
            employeeId = employee,
            localStart = "2027-01-01T10:30:00",
            serviceIds = new[] { service },
            confirm = true
        });

        var responses = await Task.WhenAll(r1, r2);
        Assert.Single(responses, r => r.IsSuccessStatusCode);
        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Conflict);
    }

    [PostgresFact]
    public async Task FailedMoveLeavesOriginalIntactAndCancelFreesSlotWithHistory()
    {
        await using var s = await AuthorizationScenario.CreateAsync();
        var (employee, service, customer, appointments) = await SetupBranchAsync(s);
        var client = s.AdminClient;

        var first = await client.PostAsJsonAsync(appointments, new
        {
            requestId = Guid.NewGuid(),
            customerId = customer,
            employeeId = employee,
            localStart = "2027-01-01T10:00:00",
            serviceIds = new[] { service },
            confirm = true
        });
        first.EnsureSuccessStatusCode();
        var firstData = (await first.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data");
        var firstId = firstData.GetProperty("id").GetGuid();
        var firstVersion = firstData.GetProperty("version").GetInt64();

        var second = await client.PostAsJsonAsync(appointments, new
        {
            requestId = Guid.NewGuid(),
            customerId = customer,
            employeeId = employee,
            localStart = "2027-01-01T12:00:00",
            serviceIds = new[] { service },
            confirm = true
        });
        second.EnsureSuccessStatusCode();
        var secondData = (await second.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data");
        var secondId = secondData.GetProperty("id").GetGuid();
        var secondVersion = secondData.GetProperty("version").GetInt64();
        var originalStart = secondData.GetProperty("startAt").GetDateTimeOffset();

        var failedMove = await client.PostAsJsonAsync($"{appointments}/{secondId}/move", new
        {
            expectedVersion = secondVersion,
            localStart = "2027-01-01T10:30:00"
        });
        Assert.Equal(HttpStatusCode.Conflict, failedMove.StatusCode);

        var reloadedSecond = await client.GetFromJsonAsync<JsonElement>($"{appointments}/{secondId}");
        Assert.Equal(originalStart, reloadedSecond.GetProperty("data").GetProperty("startAt").GetDateTimeOffset());
        Assert.Equal(secondVersion, reloadedSecond.GetProperty("data").GetProperty("version").GetInt64());

        var cancelled = await client.PostAsJsonAsync($"{appointments}/{firstId}/cancel", new
        {
            expectedVersion = firstVersion,
            reason = "Customer called to cancel"
        });
        cancelled.EnsureSuccessStatusCode();
        var cancelledData = (await cancelled.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data");
        Assert.Equal(AppointmentStatus.Cancelled, cancelledData.GetProperty("status").GetString());
        Assert.Equal(2, cancelledData.GetProperty("history").GetArrayLength());

        // Slot is now free for rebooking
        var rebooked = await client.PostAsJsonAsync(appointments, new
        {
            requestId = Guid.NewGuid(),
            customerId = customer,
            employeeId = employee,
            localStart = "2027-01-01T10:00:00",
            serviceIds = new[] { service },
            confirm = true
        });
        rebooked.EnsureSuccessStatusCode();
    }

    [PostgresFact]
    public async Task PendingHoldConsumesOnePlaceAndAssignNeverDoubleCounts()
    {
        await using var s = await AuthorizationScenario.CreateAsync();
        var (employee, service, customer, appointments) = await SetupBranchAsync(
            s, defaultMinutes: 90, serviceBuffer: 0, branchBuffer: 15);
        var client = s.AdminClient;

        var hold1 = client.PostAsJsonAsync(appointments, new
        {
            requestId = Guid.NewGuid(),
            customerId = customer,
            localStart = "2027-01-01T10:00:00",
            serviceIds = new[] { service },
            confirm = false
        });
        var hold2 = client.PostAsJsonAsync(appointments, new
        {
            requestId = Guid.NewGuid(),
            customerId = customer,
            localStart = "2027-01-01T10:00:00",
            serviceIds = new[] { service },
            confirm = false
        });

        var holdResponses = await Task.WhenAll(hold1, hold2);
        Assert.Single(holdResponses, r => r.IsSuccessStatusCode);
        Assert.Single(holdResponses, r => r.StatusCode == HttpStatusCode.Conflict);

        var winner = holdResponses.Single(r => r.IsSuccessStatusCode);
        var winnerData = (await winner.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data");
        var holdId = winnerData.GetProperty("id").GetGuid();
        var holdVersion = winnerData.GetProperty("version").GetInt64();
        Assert.Equal(AppointmentStatus.PendingAssignment, winnerData.GetProperty("status").GetString());
        Assert.Equal(0, winnerData.GetProperty("cleanupMinutes").GetInt32());

        // Convert unassigned hold to the sole eligible employee without double-counting
        var assigned = await client.PostAsJsonAsync($"{appointments}/{holdId}/assign", new
        {
            expectedVersion = holdVersion,
            employeeId = employee,
            confirm = true
        });
        assigned.EnsureSuccessStatusCode();
        var assignedData = (await assigned.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data");
        Assert.Equal(AppointmentStatus.Confirmed, assignedData.GetProperty("status").GetString());
        Assert.Equal(employee, assignedData.GetProperty("employeeId").GetGuid());

        // Zero service buffer override beat the 15-minute branch buffer -> 11:30 is allowed immediately
        var adjacent = await client.PostAsJsonAsync(appointments, new
        {
            requestId = Guid.NewGuid(),
            customerId = customer,
            employeeId = employee,
            localStart = "2027-01-01T11:30:00",
            serviceIds = new[] { service },
            confirm = true
        });
        adjacent.EnsureSuccessStatusCode();
    }
}
