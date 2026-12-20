using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using SalonOS.Infrastructure.Tests.Authorization;
using Xunit;

namespace SalonOS.Infrastructure.Tests.Employees;

public sealed class EmployeesApiTests
{
    [PostgresFact]
    public async Task CreatesListsAndAcceptsEmployeeInvitation()
    {
        await using var scenario = await AuthorizationScenario.CreateAsync();
        var payroll = await CreatePayrollCode(scenario);
        var employeePath = $"/api/v1/organizations/{scenario.OrganizationId}/employees";
        var email = $"employee-{Guid.NewGuid()}@salonos.local";
        var payload = new
        {
            email,
            fullName = "Nguyen An",
            phone = "+84901234567",
            startDate = "2026-01-01",
            branches = new[] { new { branchId = scenario.BranchAId, effectiveFrom = "2026-01-01" } },
            compensation = new
            {
                payrollCodeId = payroll.CodeId,
                revisionId = payroll.RevisionId,
                effectiveFrom = "2026-01-01",
                travelAllowance = 150000
            }
        };

        using var createdResponse = await scenario.AdminClient.PostAsJsonAsync(employeePath, payload);
        var createdBody = await createdResponse.Content.ReadAsStringAsync();
        Assert.True(createdResponse.IsSuccessStatusCode, createdBody);
        using var createdJson = JsonDocument.Parse(createdBody);
        var created = createdJson.RootElement.GetProperty("data");
        var employee = created.GetProperty("employee");
        var employeeId = employee.GetProperty("id").GetGuid();
        var token = created.GetProperty("invitationToken").GetString()!;
        Assert.Equal("EMP-000001", employee.GetProperty("code").GetString());

        using var listResponse = await scenario.AdminClient.GetAsync(employeePath);
        listResponse.EnsureSuccessStatusCode();
        var listBody = await listResponse.Content.ReadAsStringAsync();
        Assert.Contains(email, listBody, StringComparison.Ordinal);
        Assert.DoesNotContain("compensation", listBody, StringComparison.OrdinalIgnoreCase);

        using var invite = await scenario.AdminClient.GetAsync(
            $"/api/employee-invitations?token={Uri.EscapeDataString(token)}");
        invite.EnsureSuccessStatusCode();
        using var accepted = await scenario.AdminClient.PostAsJsonAsync("/api/employee-invitations/accept",
            new { token, password = "Employee-password-123" });
        accepted.EnsureSuccessStatusCode();
        using var replay = await scenario.AdminClient.PostAsJsonAsync("/api/employee-invitations/accept",
            new { token, password = "Employee-password-123" });
        Assert.Equal(HttpStatusCode.NotFound, replay.StatusCode);

        using var employeeClient = await scenario.CreateSignedInClientAsync(email, "Employee-password-123");
        using var employeeBranches = await employeeClient.GetAsync(
            $"/api/v1/organizations/{scenario.OrganizationId}/my-branches");
        employeeBranches.EnsureSuccessStatusCode();
        using var branchesJson = JsonDocument.Parse(await employeeBranches.Content.ReadAsStringAsync());
        var assignedBranch = Assert.Single(branchesJson.RootElement.GetProperty("data").EnumerateArray());
        Assert.Equal(scenario.BranchAId, assignedBranch.GetProperty("id").GetGuid());
        using var branchAccess = await employeeClient.GetAsync(
            $"/api/v1/organizations/{scenario.OrganizationId}/access?branchId={scenario.BranchAId}");
        branchAccess.EnsureSuccessStatusCode();

        using var compensation = await scenario.AdminClient.GetAsync($"{employeePath}/{employeeId}/compensation");
        compensation.EnsureSuccessStatusCode();
        Assert.Contains("150000", await compensation.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [PostgresFact]
    public async Task EditingProfileAndChangingBranchesPersistsTheNewAssignment()
    {
        await using var scenario = await AuthorizationScenario.CreateAsync();
        var start = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(10);
        var path = await CreateScheduledEmployee(scenario, start);
        var profile = new { fullName = "An Tran", phone = "0900000000", expectedVersion = 1 };
        using var updated = await scenario.AdminClient.PutAsJsonAsync(path, profile);
        Assert.True(updated.IsSuccessStatusCode, await updated.Content.ReadAsStringAsync());
        using var changed = await scenario.AdminClient.PostAsJsonAsync(path + "/branches", new
        {
            branchIds = new[] { scenario.BranchBId }, effectiveFrom = start.AddDays(1), expectedVersion = 2
        });
        var body = await changed.Content.ReadAsStringAsync();
        Assert.True(changed.IsSuccessStatusCode, body);
        using var result = JsonDocument.Parse(body);
        var data = result.RootElement.GetProperty("data");
        Assert.Equal(profile.fullName, data.GetProperty("fullName").GetString());
        Assert.Equal(3, data.GetProperty("version").GetInt64());
        var branches = data.GetProperty("branches").EnumerateArray().ToArray();
        Assert.Equal(start, branches.Single(x => x.GetProperty("branchId").GetGuid() == scenario.BranchAId)
            .GetProperty("effectiveTo").Deserialize<DateOnly>());
        Assert.Equal(start.AddDays(1), branches.Single(x => x.GetProperty("branchId").GetGuid() == scenario.BranchBId)
            .GetProperty("effectiveFrom").Deserialize<DateOnly>());
    }

    [PostgresFact]
    public async Task EarlierStartRequiresConfirmationAndReusesTheScheduledBranch()
    {
        await using var scenario = await AuthorizationScenario.CreateAsync();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var start = today.AddDays(10);
        var path = await CreateScheduledEmployee(scenario, start);
        var change = new { branchIds = new[] { scenario.BranchAId }, effectiveFrom = today, expectedVersion = 1,
            advanceStartDate = true };
        using var denied = await scenario.MemberClient.PostAsJsonAsync(path + "/branches", change);
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        using var unconfirmed = await scenario.AdminClient.PostAsJsonAsync(path + "/branches",
            change with { advanceStartDate = false });
        Assert.Equal(HttpStatusCode.BadRequest, unconfirmed.StatusCode);
        using var yesterday = await scenario.AdminClient.PostAsJsonAsync(path + "/branches",
            change with { effectiveFrom = today.AddDays(-1) });
        Assert.Equal(HttpStatusCode.BadRequest, yesterday.StatusCode);
        using var saved = await scenario.AdminClient.PostAsJsonAsync(path + "/branches", change);
        var body = await saved.Content.ReadAsStringAsync();
        Assert.True(saved.IsSuccessStatusCode, body);
        using var result = JsonDocument.Parse(body);
        var data = result.RootElement.GetProperty("data");
        Assert.Equal(today, data.GetProperty("startDate").Deserialize<DateOnly>());
        var branch = Assert.Single(data.GetProperty("branches").EnumerateArray());
        Assert.Equal(today, branch.GetProperty("effectiveFrom").Deserialize<DateOnly>());
        using var stale = await scenario.AdminClient.PostAsJsonAsync(path + "/branches", change);
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        using var pay = await scenario.AdminClient.GetAsync(path + "/compensation");
        using var payJson = JsonDocument.Parse(await pay.Content.ReadAsStringAsync());
        Assert.Equal(start, Assert.Single(payJson.RootElement.GetProperty("data").EnumerateArray())
            .GetProperty("effectiveFrom").Deserialize<DateOnly>());
    }

    [PostgresFact]
    public async Task BringingForwardAFutureTransferKeepsHistoryAndAvoidsDuplicateAssignments()
    {
        await using var scenario = await AuthorizationScenario.CreateAsync();
        var start = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1);
        var path = await CreateScheduledEmployee(scenario, start);
        var transfer = new { branchIds = new[] { scenario.BranchBId }, effectiveFrom = start.AddDays(5), expectedVersion = 1 };
        using var scheduled = await scenario.AdminClient.PostAsJsonAsync(path + "/branches", transfer);
        scheduled.EnsureSuccessStatusCode();
        var earlier = transfer with { effectiveFrom = start.AddDays(2), expectedVersion = 2 };
        using var saved = await scenario.AdminClient.PostAsJsonAsync(path + "/branches", earlier);
        var body = await saved.Content.ReadAsStringAsync();
        Assert.True(saved.IsSuccessStatusCode, body);
        using var result = JsonDocument.Parse(body);
        var branches = result.RootElement.GetProperty("data").GetProperty("branches").EnumerateArray().ToArray();
        Assert.Equal(2, branches.Length);
        Assert.Equal(start.AddDays(1), branches.Single(x => x.GetProperty("branchId").GetGuid() == scenario.BranchAId)
            .GetProperty("effectiveTo").Deserialize<DateOnly>());
        Assert.Equal(earlier.effectiveFrom, branches.Single(x => x.GetProperty("branchId").GetGuid() == scenario.BranchBId)
            .GetProperty("effectiveFrom").Deserialize<DateOnly>());
        using var repeated = await scenario.AdminClient.PostAsJsonAsync(path + "/branches", earlier with { expectedVersion = 3 });
        repeated.EnsureSuccessStatusCode();
        using var unchanged = JsonDocument.Parse(await repeated.Content.ReadAsStringAsync());
        Assert.Equal(3, unchanged.RootElement.GetProperty("data").GetProperty("version").GetInt64());
    }

    [PostgresFact]
    public async Task ChangingTheBranchOnItsStartDateDoesNotLeaveTwoOpenAssignments()
    {
        await using var scenario = await AuthorizationScenario.CreateAsync();
        var date = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1);
        var path = await CreateScheduledEmployee(scenario, date);
        using var saved = await scenario.AdminClient.PostAsJsonAsync(path + "/branches", new
        {
            branchIds = new[] { scenario.BranchBId }, effectiveFrom = date, expectedVersion = 1
        });
        saved.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await saved.Content.ReadAsStringAsync());
        var branch = Assert.Single(result.RootElement.GetProperty("data").GetProperty("branches").EnumerateArray());
        Assert.Equal(scenario.BranchBId, branch.GetProperty("branchId").GetGuid());
        Assert.Equal(date, branch.GetProperty("effectiveFrom").Deserialize<DateOnly>());
    }

    private static async Task<string> CreateScheduledEmployee(AuthorizationScenario scenario, DateOnly startDate)
    {
        var payroll = await CreatePayrollCode(scenario);
        var path = $"/api/v1/organizations/{scenario.OrganizationId}/employees";
        using var created = await scenario.AdminClient.PostAsJsonAsync(path, new
        {
            email = $"employee-{Guid.NewGuid()}@salonos.local", fullName = "Nguyen An", phone = "0901234567",
            startDate,
            branches = new[] { new { branchId = scenario.BranchAId, effectiveFrom = startDate } },
            compensation = new
            {
                payrollCodeId = payroll.CodeId, revisionId = payroll.RevisionId,
                effectiveFrom = startDate, travelAllowance = 0
            }
        });
        created.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await created.Content.ReadAsStringAsync());
        return path + "/" + json.RootElement.GetProperty("data").GetProperty("employee").GetProperty("id").GetGuid();
    }

    private static async Task<(Guid CodeId, Guid RevisionId)> CreatePayrollCode(AuthorizationScenario scenario)
    {
        var path = $"/api/v1/organizations/{scenario.OrganizationId}/payroll-codes";
        var payload = new
        {
            code = "FT-EMPLOYEE",
            description = "Full time employee",
            employmentType = "full_time",
            rate = new
            {
                effectiveFrom = "2026-01-01", currency = "VND", monthlyAmount = "10000000",
                hourlyAmount = (string?)null, overtimeAmountPerHour = "100000",
                commissionMode = "none", commissionValue = (string?)null
            }
        };
        using var response = await scenario.AdminClient.PostAsJsonAsync(path, payload);
        response.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var data = json.RootElement.GetProperty("data");
        return (data.GetProperty("id").GetGuid(), data.GetProperty("latestRate").GetProperty("id").GetGuid());
    }
}
