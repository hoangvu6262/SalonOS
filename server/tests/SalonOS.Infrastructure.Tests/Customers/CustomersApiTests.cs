using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Npgsql;
using SalonOS.Infrastructure.Tests.Authorization;
using Xunit;

namespace SalonOS.Infrastructure.Tests.Customers;

public sealed class CustomersApiTests
{
    private static async Task<JsonElement> Data(HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data");
    }

    [PostgresFact]
    public async Task ResolvesDistinctContactsWithoutChangingProfilesOrCrossingBranches()
    {
        await using var s = await AuthorizationScenario.CreateAsync();
        await using var other = await AuthorizationScenario.CreateAsync();
        var api = s.MemberClient;
        var root = $"/api/v1/organizations/{s.OrganizationId}/customers";
        var a = $"?branchId={s.BranchAId}";
        var b = $"?branchId={s.BranchBId}";
        var first = new { fullName = " Alex ", phone = "+09-(123)", email = "A@example.org" };
        Assert.Equal(HttpStatusCode.BadRequest, (await api.PostAsJsonAsync(root + a, new { fullName = "X" })).StatusCode);
        var concurrent = await Task.WhenAll(api.PostAsJsonAsync(root + a, first), api.PostAsJsonAsync(root + a, first));
        Assert.Single(concurrent, r => r.StatusCode == HttpStatusCode.Conflict);
        await Data(Assert.Single(concurrent, r => r.IsSuccessStatusCode));
        await Data(await api.PostAsJsonAsync(root + a, new { fullName = "Alex", email = "b@example.org" }));
        var match = await Data(await api.PostAsJsonAsync(root + "/match" + a, new { phone = "+09123", email = "new@example.org" }));
        Assert.Equal("existing", match.GetProperty("outcome").GetString());
        var existing = Assert.Single(match.GetProperty("matches").EnumerateArray());
        Assert.Equal("A@example.org", existing.GetProperty("email").GetString());
        var id = existing.GetProperty("id").GetGuid();
        var conflict = new { fullName = "Other", phone = "+09123", email = "B@example.org" };
        match = await Data(await api.PostAsJsonAsync(root + "/match" + a, conflict));
        Assert.Equal("conflict", match.GetProperty("outcome").GetString());
        Assert.Equal(2, match.GetProperty("matches").GetArrayLength());
        Assert.Equal(HttpStatusCode.Conflict, (await api.PostAsJsonAsync(root + a, conflict)).StatusCode);
        Assert.Equal("Alex", (await Data(await api.GetAsync($"{root}/{id}{a}"))).GetProperty("fullName").GetString());
        Assert.Single((await Data(await api.GetAsync(root + a + "&search=09-123"))).EnumerateArray());
        Assert.Empty((await Data(await api.GetAsync(root + b))).EnumerateArray());
        Assert.Equal(HttpStatusCode.NotFound, (await api.GetAsync($"{root}/{id}{b}")).StatusCode);
        await Data(await api.PostAsJsonAsync(root + b, first));
        Assert.Equal(HttpStatusCode.NotFound, (await other.AdminClient.GetAsync(root + a)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await api.GetAsync(root + $"?branchId={s.UnassignedBranchId}")).StatusCode);
        Assert.False((await api.GetAsync(root)).IsSuccessStatusCode);
        await Data(await s.AdminClient.PutAsJsonAsync($"/api/v1/organizations/{s.OrganizationId}/features/customers",
            new { isEnabled = false, expectedVersion = 1 }));
        Assert.Equal(HttpStatusCode.Forbidden, (await api.GetAsync(root + b)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await api.PostAsJsonAsync(root + a, first)).StatusCode);
    }

    [PostgresFact]
    public async Task StaffCanAssignEligibleEmployeesAndActiveSourcesOnly()
    {
        await using var s = await AuthorizationScenario.CreateAsync();
        var api = s.MemberClient;
        var org = $"/api/v1/organizations/{s.OrganizationId}";
        var root = org + "/customers";
        var branch = $"?branchId={s.BranchBId}";
        var catalog = org + "/customer-sources";
        var source = await Data(await s.AdminClient.PostAsJsonAsync(catalog,
            new { name = "Web", note = "", percentage = "0", fixedFee = "0" }));
        var sourceId = source.GetProperty("id").GetGuid();
        await using var db = new NpgsqlConnection(PostgresFactAttribute.ConnectionString);
        await db.OpenAsync();
        var ids = new[] { Guid.NewGuid(), Guid.NewGuid() };
        foreach (var id in ids)
        {
            var member = await s.AddDirectoryMemberAsync(true);
            await using var cmd = new NpgsqlCommand("""
                WITH added AS (INSERT INTO employees (organization_id,id,member_id,employee_code,full_name,phone,start_date)
                VALUES ($1,$2,$3,$4,'Sam','123',current_date) RETURNING id)
                INSERT INTO employee_branch_assignments (organization_id,id,employee_id,branch_id,effective_from)
                VALUES ($1,gen_random_uuid(),$2,$5,current_date);
                """, db);
            cmd.Parameters.AddWithValue(s.OrganizationId);
            cmd.Parameters.AddWithValue(id);
            cmd.Parameters.AddWithValue(member.MemberId);
            cmd.Parameters.AddWithValue(id.ToString("N"));
            cmd.Parameters.AddWithValue(s.BranchBId);
            await cmd.ExecuteNonQueryAsync();
        }
        var options = await Data(await api.GetAsync(root + "/responsible-employees" + branch));
        Assert.Equal(2, options.GetArrayLength());
        Assert.All(options.EnumerateArray(), x => Assert.Equal(3, x.EnumerateObject().Count()));
        var body = new { fullName = "Jo", phone = "0123", acquisitionSourceId = sourceId, responsibleEmployeeIds = ids };
        Assert.Equal(HttpStatusCode.BadRequest,
            (await api.PostAsJsonAsync(root + $"?branchId={s.BranchAId}", body)).StatusCode);
        await Data(await api.PostAsJsonAsync(root + branch, body));
        await Data(await s.AdminClient.PostAsJsonAsync($"{catalog}/{sourceId}/deactivate", new { expectedVersion = 1 }));
        var profile = Assert.Single((await Data(await api.GetAsync(root + branch))).EnumerateArray());
        Assert.Equal(2, profile.GetProperty("responsibleEmployees").GetArrayLength());
        Assert.Equal(sourceId, profile.GetProperty("acquisitionSourceId").GetGuid());
        Assert.Equal(HttpStatusCode.BadRequest,
            (await api.PostAsJsonAsync(root + branch, body with { phone = "456" })).StatusCode);
        Assert.Single((await Data(await api.GetAsync(root + branch))).EnumerateArray());
    }
}
