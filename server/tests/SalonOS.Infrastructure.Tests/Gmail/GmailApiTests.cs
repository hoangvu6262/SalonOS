using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using SalonOS.Infrastructure.Persistence;
using SalonOS.Domain.Gmail;
using SalonOS.Application.Gmail;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using SalonOS.Domain.Authorization;
using SalonOS.Infrastructure.Tests.Authorization;
using Xunit;

namespace SalonOS.Infrastructure.Tests.Gmail;

[Collection("Gmail queue")]
public class GmailApiTests
{
    [PostgresFact]
    public async Task AtomicRoutingRejectsForeignLinksAndStaleSaves()
    {
        await using var s = await AuthorizationScenario.CreateAsync();
        await using var other = await AuthorizationScenario.CreateAsync();
        await using var scope = s.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SalonOSDbContext>();
        var id = Guid.NewGuid();
        var source = Guid.NewGuid();
        db.GmailConnections.Add(new() { OrganizationId = s.OrganizationId, Id = id,
            Email = "routing@example.org", Status = ConnectionState.Disabled, StartDate = new(2026, 1, 1) });
        db.CustomerSources.Add(new() { OrganizationId = s.OrganizationId, Id = source,
            Name = "Test", Note = "", Percentage = 0, FixedFee = 0 });
        await db.SaveChangesAsync();
        var url = $"/api/v1/organizations/{s.OrganizationId}/gmail-connections/{id}/routing";
        RoutingEdit Edit(Guid branch) => new(1, [new("salon_board", source, true,
            [new(branch, "001", "Test", null)], [])]);
        await s.GrantBranchPermissionAsync(PermissionCodes.GmailManageRouting);
        Assert.Equal(HttpStatusCode.NotFound, (await s.MemberClient.GetAsync(url + $"?branchId={s.BranchAId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.AdminClient.GetAsync(url)).StatusCode);
        Assert.False((await s.AdminClient.PutAsJsonAsync(url, Edit(other.BranchAId))).IsSuccessStatusCode);
        var attempts = await Task.WhenAll(s.AdminClient.PutAsJsonAsync(url, Edit(s.BranchAId)),
            s.AdminClient.PutAsJsonAsync(url, Edit(s.BranchAId)));
        Assert.Single(attempts, r => r.IsSuccessStatusCode);
        Assert.Single(attempts, r => r.StatusCode == HttpStatusCode.Conflict);
        Assert.Contains("001", await s.AdminClient.GetStringAsync(url));
        await db.CustomerSources.Where(x => x.Id == source && x.OrganizationId == s.OrganizationId)
            .ExecuteUpdateAsync(u => u.SetProperty(x => x.IsActive, false));
        var staleSource = Edit(s.BranchAId) with { Version = 2 };
        Assert.False((await s.AdminClient.PutAsJsonAsync(url, staleSource)).IsSuccessStatusCode);
        var off = staleSource with { Sources = [staleSource.Sources[0] with { Enabled = false }] };
        (await s.AdminClient.PutAsJsonAsync(url, off)).EnsureSuccessStatusCode();
    }

    [PostgresFact]
    public async Task RoutingDoesNotGrantConnectionAdministration()
    {
        await using var s = await AuthorizationScenario.CreateAsync();
        var root = $"/api/v1/organizations/{s.OrganizationId}/gmail-connections";
        var query = $"?branchId={s.BranchAId}";
        await s.GrantBranchPermissionAsync(PermissionCodes.GmailManageRouting);
        Assert.Equal(HttpStatusCode.OK, (await s.MemberClient.GetAsync(root + "/routing" + query)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await s.MemberClient.GetAsync(root + "/routing")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await s.MemberClient.GetAsync(root + query)).StatusCode);
    }
    private sealed class Consent : IGoogleAuthorization
    {
        public bool Configured => true;
        private Challenge? state;
        public string Email = "test@example.org";
        public string Url(Challenge input) { state = input; return "state"; }
        public Challenge? Read(string value) => value == "state" ? state : null;
        public Task<Grant> ExchangeAsync(string code, string verifier, CancellationToken ct) =>
            Task.FromResult(new Grant(Email, "fake-refresh-token", null));
        public Task<bool> RevokeAsync(string token, CancellationToken ct) => Task.FromResult(token == "fake-refresh-token");
    }

    [PostgresFact]
    public async Task CallbackIsSingleUseAndReconnectChecksMailbox()
    {
        var fake = new Consent();
        await using var s = await AuthorizationScenario.CreateAsync(services => services.AddSingleton<IGoogleAuthorization>(fake));
        var root = $"/api/v1/organizations/{s.OrganizationId}/gmail-connections";
        var api = s.AdminClient;
        const string callback = "/api/v1/gmail/oauth/complete";
        var grant = new { state = "state", code = "test" };
        (await api.PostAsJsonAsync(root + "/authorize", new { startDate = "2026-01-01" })).EnsureSuccessStatusCode();
        Assert.False((await s.MemberClient.PostAsJsonAsync(callback, grant)).IsSuccessStatusCode);
        (await api.PostAsJsonAsync(callback, grant)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.BadRequest, (await api.PostAsJsonAsync(callback, grant)).StatusCode);
        var response = await api.GetStringAsync(root);
        Assert.DoesNotContain("fake-refresh-token", response);
        var row = JsonDocument.Parse(response).RootElement.GetProperty("data")[0];
        var path = root + "/" + row.GetProperty("id").GetString();
        var version = row.GetProperty("version").GetInt64();
        (await api.PostAsJsonAsync(path + "/reconnect", new { version })).EnsureSuccessStatusCode();
        fake.Email = "wrong@example.org";
        Assert.Equal(HttpStatusCode.Conflict, (await api.PostAsJsonAsync(callback, grant)).StatusCode);
        var first = await api.PostAsJsonAsync(path + "/sync", new { version });
        var second = await api.PostAsJsonAsync(path + "/sync", new { version });
        Assert.Equal(await first.EnsureSuccessStatusCode().Content.ReadAsStringAsync(),
            await second.EnsureSuccessStatusCode().Content.ReadAsStringAsync());
        (await api.PostAsJsonAsync(path + "/disable", new { version })).EnsureSuccessStatusCode();
        version++;
        Assert.Equal(HttpStatusCode.Conflict, (await api.PostAsJsonAsync(path + "/sync", new { version })).StatusCode);
        Assert.Contains("Stopped", await api.GetStringAsync(path + "/sync-runs"));
        (await api.PostAsJsonAsync(path + "/disconnect", new { version })).EnsureSuccessStatusCode();
        Assert.Contains("Disconnected", await api.GetStringAsync(root));
        version++;
        Assert.Equal(HttpStatusCode.Conflict, (await api.PostAsJsonAsync(path + "/enable", new { version })).StatusCode);
        fake.Email = "test@example.org";
        (await api.PostAsJsonAsync(path + "/reconnect", new { version })).EnsureSuccessStatusCode();
        (await api.PostAsJsonAsync(callback, grant)).EnsureSuccessStatusCode();
        Assert.Contains("Active", await api.GetStringAsync(root));
        await s.GrantBranchPermissionAsync(PermissionCodes.GmailConfigureConnections);
        var query = $"?branchId={s.BranchAId}";
        Assert.DoesNotContain(fake.Email, await s.MemberClient.GetStringAsync(root + query));
        Assert.Equal(HttpStatusCode.NotFound, (await s.MemberClient.GetAsync(path + "/sync-runs" + query)).StatusCode);
        Assert.False((await s.MemberClient.PostAsJsonAsync(path + "/disable" + query, new { version = version + 1 })).IsSuccessStatusCode);
        Assert.Contains("Active", await api.GetStringAsync(root));
    }

    [PostgresFact]
    public async Task BranchGrantDoesNotExposeSharedOrForeignInboxes()
    {
        await using var s = await AuthorizationScenario.CreateAsync();
        await using var foreign = await AuthorizationScenario.CreateAsync();
        var root = $"/api/v1/organizations/{s.OrganizationId}/gmail-connections";
        var branch = root + $"?branchId={s.BranchAId}";
        Assert.Equal(HttpStatusCode.OK, (await s.AdminClient.GetAsync(root)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await foreign.AdminClient.GetAsync(root)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await s.MemberClient.GetAsync(branch)).StatusCode);
        await s.GrantBranchPermissionAsync(PermissionCodes.GmailConfigureConnections);
        Assert.Equal(HttpStatusCode.OK, (await s.MemberClient.GetAsync(branch)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await s.MemberClient.GetAsync(root + $"/routing?branchId={s.BranchAId}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await s.MemberClient.GetAsync(root)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await s.MemberClient.PostAsJsonAsync(root + "/authorize",
            new { startDate = "2026-01-01" })).StatusCode);
        await s.AdminClient.PutAsJsonAsync($"/api/v1/organizations/{s.OrganizationId}/features/gmail",
            new { isEnabled = false, expectedVersion = 1 });
        Assert.Equal(HttpStatusCode.Forbidden, (await s.AdminClient.GetAsync(root)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await s.AdminClient.GetAsync(root + "/routing")).StatusCode);
    }
}
