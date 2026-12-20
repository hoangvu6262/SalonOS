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
