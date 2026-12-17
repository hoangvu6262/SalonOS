using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using SalonOS.Domain.Authorization;
using SalonOS.Infrastructure.Tests.Authorization;
using Xunit;

namespace SalonOS.Infrastructure.Tests.PayrollCodes;

public sealed class PayrollCodesApiTests
{
    [PostgresFact]
    public async Task UniqueWithinTenantAndReadableByLiteralSearch()
    {
        await using var first = await AuthorizationScenario.CreateAsync();
        await using var second = await AuthorizationScenario.CreateAsync();
        var firstPath = Path(first);
        var secondPath = Path(second);
        Assert.Empty(await ReadAsync<CodeProbe[]>(first.AdminClient, firstPath));

        var created = await CreateAsync(first.AdminClient, firstPath, "  FT_NAIL%  ");
        Assert.Equal("FT_NAIL%", created.Code);
        Assert.Equal("JPY", created.LatestRate.Currency);
        Assert.Equal(240000m, created.LatestRate.MonthlyAmount);
        using var duplicate = await first.AdminClient.PostAsJsonAsync(firstPath, Payload("ft_nail%"));
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        using var error = JsonDocument.Parse(await duplicate.Content.ReadAsStringAsync());
        var body = error.RootElement.GetProperty("error");
        Assert.Equal("payroll_codes.duplicate_code", body.GetProperty("code").GetString());
        Assert.True(body.GetProperty("fieldErrors").TryGetProperty("code", out _));

        var other = await CreateAsync(second.AdminClient, secondPath, "FT_NAIL%");
        Assert.NotEqual(created.Id, other.Id);
        Assert.Single(await ReadAsync<CodeProbe[]>(first.AdminClient, firstPath + "?search=%25"));
        Assert.Empty(await ReadAsync<CodeProbe[]>(first.AdminClient, firstPath + "?search=notfound"));
        var escapedPath = secondPath + "/" + created.Id;
        Assert.Equal(HttpStatusCode.NotFound, (await second.AdminClient.GetAsync(escapedPath + "/revisions")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await second.AdminClient.PutAsJsonAsync(escapedPath,
            new { expectedVersion = 1, description = "Foreign" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await first.AdminClient.GetAsync(secondPath)).StatusCode);
    }

    [PostgresFact]
    public async Task HistorySurvivesConcurrentEditsAndRetirement()
    {
        await using var scenario = await AuthorizationScenario.CreateAsync();
        var code = await CreateAsync(scenario.AdminClient, Path(scenario), "FT-HISTORY");
        var url = Path(scenario) + "/" + code.Id;
        var earlier = new { expectedVersion = code.Version, rate = Rate("2027-01-01", "245000") };
        using var invalid = await scenario.AdminClient.PostAsJsonAsync(url + "/revisions", earlier);
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);

        var payload = new { expectedVersion = code.Version, rate = Rate("2027-02-01", "250000") };
        var responses = await Task.WhenAll(
            scenario.AdminClient.PostAsJsonAsync(url + "/revisions", payload),
            scenario.AdminClient.PostAsJsonAsync(url + "/revisions", payload));
        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.OK);
        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Conflict);
        foreach (var response in responses) response.Dispose();

        var updated = Assert.Single(await ReadAsync<CodeProbe[]>(scenario.AdminClient, Path(scenario)));
        Assert.Equal(2, updated.Version);
        using var renamed = await scenario.AdminClient.PutAsJsonAsync(url, new { expectedVersion = 2, description = "New description" });
        renamed.EnsureSuccessStatusCode();
        using var retired = await scenario.AdminClient.PostAsJsonAsync(url + "/retire", new { expectedVersion = 3 });
        retired.EnsureSuccessStatusCode();
        var retiredCode = (await retired.Content.ReadFromJsonAsync<Envelope<CodeProbe>>())!.Data;
        Assert.False(retiredCode.IsActive);
        var rates = await ReadAsync<RateProbe[]>(scenario.AdminClient, url + "/revisions");
        Assert.Equal(2, rates.Length);
        Assert.Equal(250000m, rates[0].MonthlyAmount);
        Assert.Equal(code.LatestRate, rates[1]);
        using var blocked = await scenario.AdminClient.PostAsJsonAsync(url + "/revisions",
            new { expectedVersion = 4, rate = Rate("2027-03-01", "255000") });
        Assert.Equal(HttpStatusCode.Conflict, blocked.StatusCode);
        Assert.Equal(2, (await ReadAsync<RateProbe[]>(scenario.AdminClient, url + "/revisions")).Length);
    }

    [PostgresFact]
    public async Task RequiresOrganizationPermissionAndEnabledPayrollForAllOperations()
    {
        await using var scenario = await AuthorizationScenario.CreateAsync();
        var path = Path(scenario);
        var code = await CreateAsync(scenario.AdminClient, path, "FT-PRIVATE");
        var history = path + "/" + code.Id + "/revisions";
        await scenario.GrantBranchPermissionAsync(PermissionCodes.PayrollManageCodes);
        Assert.Equal(HttpStatusCode.Forbidden, (await scenario.MemberClient.GetAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await scenario.MemberClient.GetAsync(history)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await scenario.MemberClient.PostAsJsonAsync(path, Payload("FT-OTHER"))).StatusCode);
        using var disable = await scenario.AdminClient.PutAsJsonAsync(
            $"/api/v1/organizations/{scenario.OrganizationId}/features/payroll", new { isEnabled = false, expectedVersion = 1 });
        disable.EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Forbidden, (await scenario.AdminClient.GetAsync(history)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await scenario.AdminClient.PostAsJsonAsync(path, Payload("FT-OUT"))).StatusCode);
    }

    private static string Path(AuthorizationScenario scenario) => $"/api/v1/organizations/{scenario.OrganizationId}/payroll-codes";
    private static object Rate(string date, string monthlyAmount) => new
    {
        effectiveFrom = date, currency = " jpy ", monthlyAmount, hourlyAmount = (string?)null,
        overtimeAmountPerHour = "1500", commissionMode = "none", commissionValue = (string?)null
    };
    private static object Payload(string code) => new
    {
        code, description = "Fictional full-time code", employmentType = "full_time", rate = Rate("2027-01-01", "240000")
    };

    private static async Task<CodeProbe> CreateAsync(HttpClient client, string path, string code)
    {
        using var response = await client.PostAsJsonAsync(path, Payload(code));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<Envelope<CodeProbe>>())!.Data;
    }

    private static async Task<T> ReadAsync<T>(HttpClient client, string path) =>
        (await client.GetFromJsonAsync<Envelope<T>>(path))!.Data;

    private sealed record Envelope<T>(T Data);
    private sealed record CodeProbe(Guid Id, string Code, long Version, bool IsActive, RateProbe LatestRate);
    private sealed record RateProbe(Guid Id, string Currency,
        [property: JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] decimal MonthlyAmount, DateOnly EffectiveFrom);
}
