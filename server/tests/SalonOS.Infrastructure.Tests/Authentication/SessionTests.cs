using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SalonOS.Application.Authentication.SetPassword;
using SalonOS.Application.Organizations.ProvisionOrganization;
using SalonOS.Infrastructure.Persistence;
using Xunit;

namespace SalonOS.Infrastructure.Tests.Authentication;

public sealed class SessionTests
{
    private const string Login = "/api/auth/login";
    private const string Session = "/api/auth/session";
    private const string Logout = "/api/auth/logout";

    [PostgresFact]
    public async Task OnlyCurrentMembershipsAreVisibleAndRevokedCookiesCannotBeReplayed()
    {
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.UseSetting("ConnectionStrings:SalonOS", PostgresFactAttribute.ConnectionString)
                .ConfigureServices(services => services.AddDataProtection().UseEphemeralDataProtectionProvider())
                .ConfigureLogging(logging => logging.ClearProviders().AddConsole()));
        using var client = factory.CreateClient(new()
        {
            BaseAddress = new Uri("https://localhost"),
            HandleCookies = false,
            AllowAutoRedirect = false
        });
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SalonOSDbContext>();
        var provision = ActivatorUtilities.CreateInstance<ProvisionOrganizationHandler>(scope.ServiceProvider);
        var passwords = ActivatorUtilities.CreateInstance<SetPasswordHandler>(scope.ServiceProvider);
        var email = $"{Guid.NewGuid():N}@example.com";
        var password = Guid.NewGuid().ToString();
        var ids = new[] { Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid() };
        var stranger = $"other-{email}";
        var credentials = new { email = $" {email.ToUpperInvariant()} ", password };

        async Task<string> SignIn()
        {
            var response = await client.PostAsJsonAsync(Login, credentials);
            response.EnsureSuccessStatusCode();
            var header = Assert.Single(response.Headers.GetValues("Set-Cookie"));
            Assert.Contains("httponly", header, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("secure", header, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("samesite=strict", header, StringComparison.OrdinalIgnoreCase);
            var cookie = header.Split(';')[0];
            client.DefaultRequestHeaders.Remove("Cookie");
            client.DefaultRequestHeaders.Add("Cookie", cookie);
            return cookie;
        }

        async Task AssertVisible(params Guid[] expected)
        {
            var response = await client.GetAsync(Session);
            response.EnsureSuccessStatusCode();
            Assert.True(response.Headers.CacheControl?.NoStore);
            var envelope = await response.Content.ReadFromJsonAsync<Envelope<Snapshot>>();
            var data = envelope!.Data;
            Assert.Equal(email, data!.Email);
            Assert.Equal(expected.Order(), data.Organizations.Select(x => x.Id).Order());
        }

        try
        {
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health/live")).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(Session)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync(Login, credentials)).StatusCode);
            client.DefaultRequestHeaders.Add("X-SalonOS-Request", "1");
            var first = await provision.HandleAsync(new(ids[0], "First", "Main", "UTC", email), default);
            await provision.HandleAsync(new(ids[1], "Second", "Main", "UTC", email), default);
            await provision.HandleAsync(new(ids[2], "Other", "Main", "UTC", stranger), default);
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync(Login, credentials)).StatusCode);
            await Assert.ThrowsAsync<ArgumentException>(() => passwords.HandleAsync(first.AccountId, "short", default));
            await passwords.HandleAsync(first.AccountId, password, default);
            Assert.Equal(HttpStatusCode.Unauthorized,
                (await client.PostAsJsonAsync(Login, new { email, password = password + "x" })).StatusCode);
            var cookie = await SignIn();
            await AssertVisible(ids[0], ids[1]);
            var rotated = await SignIn();
            Assert.NotEqual(cookie, rotated);
            client.DefaultRequestHeaders.Remove("Cookie");
            client.DefaultRequestHeaders.Add("Cookie", cookie);
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(Session)).StatusCode);
            client.DefaultRequestHeaders.Remove("Cookie");
            client.DefaultRequestHeaders.Add("Cookie", rotated);
            await db.OrganizationMembers.Where(m => m.OrganizationId == ids[1])
                .ExecuteUpdateAsync(update => update.SetProperty(m => m.IsActive, false));
            await AssertVisible(ids[0]);
            client.DefaultRequestHeaders.Remove("X-SalonOS-Request");
            Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsync(Logout, null)).StatusCode);
            client.DefaultRequestHeaders.Add("X-SalonOS-Request", "1");
            var logout = await client.PostAsync(Logout, null);
            Assert.Equal(HttpStatusCode.OK, logout.StatusCode);
            Assert.True((await logout.Content.ReadFromJsonAsync<Envelope<object?>>())!.Success);
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(Session)).StatusCode);
            Assert.NotEqual(rotated, await SignIn());
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                UPDATE login_sessions SET expires_at = now() - interval '1 second'
                WHERE credential_id IN (SELECT id FROM account_credentials WHERE account_id = {first.AccountId})
                """);
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(Session)).StatusCode);
            await SignIn();
            await passwords.HandleAsync(first.AccountId, password, default);
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(Session)).StatusCode);
            await SignIn();
            await db.OrganizationMembers.Where(m => m.OrganizationId == ids[0])
                .ExecuteUpdateAsync(update => update.SetProperty(m => m.IsActive, false));
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(Session)).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync(Login, credentials)).StatusCode);
        }
        finally
        {
            await db.PermissionAuditEvents.Where(x => ids.Contains(x.OrganizationId)).ExecuteDeleteAsync();
            await db.RoleAssignments.Where(x => ids.Contains(x.OrganizationId)).ExecuteDeleteAsync();
            await db.RolePermissions.Where(x => ids.Contains(x.OrganizationId)).ExecuteDeleteAsync();
            await db.Roles.Where(x => ids.Contains(x.OrganizationId)).ExecuteDeleteAsync();
            await db.OrganizationFeatures.Where(x => ids.Contains(x.OrganizationId)).ExecuteDeleteAsync();
            await db.BranchMembers.Where(m => ids.Contains(m.OrganizationId)).ExecuteDeleteAsync();
            await db.OrganizationMembers.Where(m => ids.Contains(m.OrganizationId)).ExecuteDeleteAsync();
            await db.Branches.Where(b => ids.Contains(b.OrganizationId)).ExecuteDeleteAsync();
            await db.Organizations.Where(o => ids.Contains(o.Id)).ExecuteDeleteAsync();
            await db.Accounts.Where(a => a.Email == email || a.Email == stranger).ExecuteDeleteAsync();
        }
    }

    private sealed record Snapshot(string Email, Organization[] Organizations);
    private sealed record Organization(Guid Id);
    private sealed record Envelope<T>(bool Success, T Data);
}
