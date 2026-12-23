using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using SalonOS.Infrastructure.Tests.Authorization;
using Xunit;

namespace SalonOS.Infrastructure.Tests.Services;

public sealed class ServicesApiTests
{
    [PostgresFact]
    public async Task StaleCatalogEditCannotOverwrite()
    {
        await using var s = await AuthorizationScenario.CreateAsync();
        var path = $"/api/v1/organizations/{s.OrganizationId}/services";
        var input = new { code = "GEL", name = "Gel Nail", defaultMinutes = 60, isActive = true };
        var created = await s.AdminClient.PostAsJsonAsync(path, input);
        created.EnsureSuccessStatusCode();
        var data = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data");
        var url = $"{path}/{data.GetProperty("id").GetGuid()}";
        var edit = new { input.code, input.name, defaultMinutes = 75, input.isActive, expectedVersion = 1 };
        (await s.AdminClient.PutAsJsonAsync(url, edit)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Conflict, (await s.AdminClient.PutAsJsonAsync(url, edit)).StatusCode);
    }

    [PostgresFact]
    public async Task BranchWriteCannotChangeOrganizationDefaultsOrReuseAStaleVersion()
    {
        await using var s = await AuthorizationScenario.CreateAsync();
        var path = $"/api/v1/organizations/{s.OrganizationId}/services";
        var location = $"?branchId={s.BranchAId}";
        var client = s.MemberClient;
        var defaults = new { bufferMinutes = 15, expectedVersion = 0 };
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PutAsJsonAsync(path + "/buffer", defaults)).StatusCode);
        (await s.AdminClient.PutAsJsonAsync(path + "/buffer", defaults)).EnsureSuccessStatusCode();
        var branch = path + "/buffer" + location;
        (await client.PutAsJsonAsync(branch, new { bufferMinutes = 0, expectedVersion = 0 })).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Conflict, (await client.PutAsJsonAsync(branch, defaults)).StatusCode);
        var data = (await client.GetFromJsonAsync<JsonElement>(path + location)).GetProperty("data");
        Assert.Equal(0, data.GetProperty("branchBuffer").GetInt32());
        Assert.Equal(15, data.GetProperty("organizationBuffer").GetInt32());
        (await client.PutAsJsonAsync(branch, new { bufferMinutes = (int?)null, expectedVersion = 1 })).EnsureSuccessStatusCode();
        data = (await client.GetFromJsonAsync<JsonElement>(path + location)).GetProperty("data");
        Assert.Equal(JsonValueKind.Null, data.GetProperty("branchBuffer").ValueKind);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PutAsJsonAsync(
            path + $"/buffer?branchId={s.BranchBId}", defaults)).StatusCode);
    }
}
