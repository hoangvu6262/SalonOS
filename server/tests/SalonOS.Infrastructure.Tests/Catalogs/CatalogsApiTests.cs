using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using SalonOS.Domain.Authorization;
using SalonOS.Infrastructure.Tests.Authorization;
using Xunit;

namespace SalonOS.Infrastructure.Tests.Catalogs;

public sealed class CatalogsApiTests
{
    private const string Payments = "payment-methods";
    private const string Sources = "customer-sources";
    private static string Root(AuthorizationScenario s, string kind) => $"/api/v1/organizations/{s.OrganizationId}/{kind}";
    private static object Input(string name, long version = 1) =>
        new { name, note = " literal_% ", percentage = "2.125", fixedFee = "2500.1234", currency = " vnd ", expectedVersion = version };

    private static async Task<JsonElement> Data(HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data");
    }

    [PostgresFact]
    public async Task LifecyclePreservesReferencesAndChecksVersion()
    {
        await using var s = await AuthorizationScenario.CreateAsync();
        var admin = s.AdminClient;
        var branch = $"?branchId={s.BranchAId}";
        foreach (var kind in new[] { Payments, Sources })
        {
            var path = Root(s, kind);
            Assert.Empty((await Data(await admin.GetAsync(path))).EnumerateArray());
            var created = await Data(await admin.PostAsJsonAsync(path, Input(" Card ")));
            var url = path + "/" + created.GetProperty("id").GetGuid();
            Assert.Equal("Card", created.GetProperty("name").GetString());
            Assert.Equal("literal_%", created.GetProperty("note").GetString());
            Assert.Equal("2.125", created.GetProperty("percentage").GetString());
            if (kind == Sources)
            {
                Assert.Equal("VND", created.GetProperty("currency").GetString());
                Assert.Equal("2500.1234", created.GetProperty("fixedFee").GetString());
            }
            Assert.Single((await Data(await s.MemberClient.GetAsync(path + branch + "&search=_%25"))).EnumerateArray());
            Assert.Empty((await Data(await admin.GetAsync(path + "?search=__"))).EnumerateArray());
            var updates = await Task.WhenAll(admin.PutAsJsonAsync(url, Input("A")), admin.PutAsJsonAsync(url, Input("B")));
            var winner = await Data(Assert.Single(updates, x => x.StatusCode == HttpStatusCode.OK));
            Assert.Single(updates, x => x.StatusCode == HttpStatusCode.Conflict);
            var inactive = await Data(await admin.PostAsJsonAsync(url + "/deactivate", new { expectedVersion = 2 }));
            Assert.False(inactive.GetProperty("isActive").GetBoolean());
            Assert.Empty((await Data(await s.MemberClient.GetAsync(path + branch))).EnumerateArray());
            Assert.Single((await Data(await admin.GetAsync(path + "?includeInactive=true"))).EnumerateArray());
            var old = await Data(await s.MemberClient.GetAsync(url + branch));
            Assert.Equal(winner.GetProperty("name").GetString(), old.GetProperty("name").GetString());
            var duplicate = await admin.PostAsJsonAsync(path, Input(old.GetProperty("name").GetString()!.ToLowerInvariant()));
            Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
            var error = (await duplicate.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("error");
            Assert.True(error.GetProperty("fieldErrors").TryGetProperty("name", out _));
            Assert.Equal(HttpStatusCode.Conflict,
                (await admin.PostAsJsonAsync(url + "/reactivate", new { expectedVersion = 2 })).StatusCode);
            var active = await Data(await admin.PostAsJsonAsync(url + "/reactivate", new { expectedVersion = 3 }));
            Assert.True(active.GetProperty("isActive").GetBoolean());
            Assert.Equal(created.GetProperty("id").GetGuid(), active.GetProperty("id").GetGuid());
            Assert.Single((await Data(await s.MemberClient.GetAsync(path + $"?branchId={s.BranchBId}"))).EnumerateArray());
        }
    }

    [PostgresFact]
    public async Task RejectsMissingValuesAndInvalidRates()
    {
        await using var s = await AuthorizationScenario.CreateAsync();
        foreach (var body in new object[] {
            new { name = "Cash" }, new { name = "Cash", percentage = "-1" },
            new { name = "Cash", percentage = "100.0001" }, new { name = "Cash", percentage = "1.00001" } })
            Assert.Equal(HttpStatusCode.BadRequest, (await s.AdminClient.PostAsJsonAsync(Root(s, Payments), body)).StatusCode);
        foreach (var body in new object[] {
            new { name = "Web", percentage = "0" }, new { name = "Web", percentage = "0", fixedFee = "2" },
            new { name = "Web", percentage = "0", fixedFee = "-1" } })
            Assert.Equal(HttpStatusCode.BadRequest, (await s.AdminClient.PostAsJsonAsync(Root(s, Sources), body)).StatusCode);
        await Data(await s.AdminClient.PostAsJsonAsync(Root(s, Sources), new { name = "Web", percentage = "0", fixedFee = "0" }));
    }

    [PostgresFact]
    public async Task EnforcesScopeAndFeatureEvenForDirectRequests()
    {
        await using var s = await AuthorizationScenario.CreateAsync();
        await using var other = await AuthorizationScenario.CreateAsync();
        await s.GrantBranchPermissionAsync(PermissionCodes.CatalogsManage);
        foreach (var kind in new[] { Payments, Sources })
        {
            var path = Root(s, kind);
            var second = Root(other, kind);
            var created = await Data(await s.AdminClient.PostAsJsonAsync(path, Input("Card")));
            await Data(await other.AdminClient.PostAsJsonAsync(second, Input("Card")));
            var foreign = second + "/" + created.GetProperty("id").GetGuid();
            Assert.Equal(HttpStatusCode.NotFound, (await other.AdminClient.GetAsync(foreign)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await other.AdminClient.PutAsJsonAsync(foreign, Input("Wrong"))).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await s.AdminClient.GetAsync(second)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await s.MemberClient.GetAsync(path + $"?branchId={s.UnassignedBranchId}")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await s.MemberClient.GetAsync(path)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await s.MemberClient.GetAsync(path + $"?branchId={s.BranchAId}&includeInactive=true")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await s.MemberClient.PostAsJsonAsync(path, Input("Other"))).StatusCode);
        }
        await Data(await s.AdminClient.PutAsJsonAsync($"/api/v1/organizations/{s.OrganizationId}/features/catalogs",
            new { isEnabled = false, expectedVersion = 1 }));
        Assert.Equal(HttpStatusCode.Forbidden, (await s.AdminClient.GetAsync(Root(s, Payments))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await s.AdminClient.PostAsJsonAsync(Root(s, Sources), Input("X"))).StatusCode);
    }
}
