using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using SalonOS.Domain.Authorization;
using SalonOS.Domain.Gmail;
using SalonOS.Infrastructure.Persistence;
using SalonOS.Infrastructure.Tests.Authorization;
using Xunit;

namespace SalonOS.Infrastructure.Tests.Gmail;

[Collection("Gmail queue")]
public sealed class GmailBookingTests
{
    [PostgresFact]
    public async Task ViewingBookingsGrantsNoLifecycleOrRoutingRightsAndChecksActualMailbox()
    {
        await using var s = await AuthorizationScenario.CreateAsync();
        await using var other = await AuthorizationScenario.CreateAsync();
        await using var scope = s.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SalonOSDbContext>();
        var root = $"/api/v1/organizations/{s.OrganizationId}/gmail-connections";
        var branch = $"?branchId={s.BranchAId}";
        var own = Guid.NewGuid();
        var shared = Guid.NewGuid();
        var sibling = Guid.NewGuid();
        foreach (var id in new[] { own, shared, sibling })
            db.GmailConnections.Add(new() { OrganizationId = s.OrganizationId, Id = id,
                BranchId = id == shared ? null : id == own ? s.BranchAId : s.BranchBId,
                Status = ConnectionState.Active, Email = $"{id}@example.org", StartDate = new(2026, 1, 1) });
        await db.SaveChangesAsync();
        var list = root + "/booking-inboxes";
        var path = $"{root}/{own}/bookings";
        Assert.Equal(HttpStatusCode.Forbidden, (await s.MemberClient.GetAsync(path + branch)).StatusCode);
        await s.GrantBranchPermissionAsync(PermissionCodes.GmailViewBookings);
        var inboxes = await s.MemberClient.GetStringAsync(list + branch);
        Assert.Contains(own.ToString(), inboxes);
        Assert.DoesNotContain(shared.ToString(), inboxes);
        Assert.DoesNotContain(sibling.ToString(), inboxes);
        Assert.Equal(HttpStatusCode.OK, (await s.MemberClient.GetAsync(path + branch)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await s.MemberClient.GetAsync(root + branch)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await s.MemberClient.GetAsync(root + "/routing" + branch)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await s.MemberClient.GetAsync(list)).StatusCode);
        foreach (var id in new[] { shared, sibling })
            Assert.Equal(HttpStatusCode.NotFound, (await s.MemberClient.GetAsync($"{root}/{id}/bookings" + branch)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.AdminClient.GetAsync(path + branch)).StatusCode);
        (await s.AdminClient.PutAsJsonAsync($"/api/v1/organizations/{s.OrganizationId}/features/gmail",
            new { isEnabled = false, expectedVersion = 1 })).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Forbidden, (await s.MemberClient.GetAsync(path + branch)).StatusCode);
    }

    [PostgresFact]
    public async Task DedicatedMailboxChecksEmployeeAssignmentOnTheVisitDay()
    {
        await using var s = await AuthorizationScenario.CreateAsync();
        await using var scope = s.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SalonOSDbContext>();
        var member = await s.AddDirectoryMemberAsync(true);
        var employee = Guid.NewGuid();
        var id = Guid.NewGuid();
        db.Employees.Add(new(s.OrganizationId, employee, member.MemberId, "EMP", "Example", "",
            new(2025, 1, 1), null, 1));
        db.EmployeeBranchAssignments.Add(new(s.OrganizationId, Guid.NewGuid(), employee, s.BranchAId,
            new(2025, 1, 1), new(2026, 12, 31)));
        db.GmailConnections.Add(new() { OrganizationId = s.OrganizationId, Id = id, BranchId = s.BranchAId,
            Status = ConnectionState.Active, Email = "test@example.org", StartDate = new(2026, 1, 1) });
        foreach (var year in new[] { 2026, 2027 })
            db.GmailMessages.Add(new() { OrganizationId = s.OrganizationId, ConnectionId = id,
                MessageId = $"msg-{year}", Status = MessageState.Parsed, ProcessedAt = DateTimeOffset.UtcNow,
                Result = JsonSerializer.Serialize(new BookingCandidate(MessageState.Parsed, $"TEST-{year}",
                    new DateTime(year, 1, 5, 13, 0, 0), Routing: new(s.BranchAId, employee, null))) });
        await db.SaveChangesAsync();
        var url = $"/api/v1/organizations/{s.OrganizationId}/gmail-connections/{id}/bookings?branchId={s.BranchAId}";
        await s.GrantBranchPermissionAsync(PermissionCodes.GmailManageRouting);
        await s.GrantBranchPermissionAsync(PermissionCodes.GmailConfigureConnections);
        Assert.Equal(HttpStatusCode.Forbidden, (await s.MemberClient.GetAsync(url)).StatusCode);
        await s.GrantBranchPermissionAsync(PermissionCodes.GmailViewBookings);
        Assert.Contains("Example", await s.MemberClient.GetStringAsync(url + "&search=2026"));
        Assert.DoesNotContain("Example", await s.MemberClient.GetStringAsync(url + "&search=2027"));
    }

    [PostgresFact]
    public async Task FiltersBeforePagingAndReturnsOnlyBookingFields()
    {
        await using var s = await AuthorizationScenario.CreateAsync();
        await using var scope = s.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SalonOSDbContext>();
        var id = Guid.NewGuid();
        db.GmailConnections.Add(new() { OrganizationId = s.OrganizationId, Id = id, Status = ConnectionState.Active,
            Email = "preview@example.org", StartDate = new(2026, 1, 1) });
        var now = DateTimeOffset.UtcNow;
        for (var i = 0; i < 22; i++)
        {
            var status = i == 0 ? MessageState.NeedsReview : MessageState.Parsed;
            db.GmailMessages.Add(new() { OrganizationId = s.OrganizationId, ConnectionId = id,
                MessageId = $"msg-{i:D2}", Status = status, ProcessedAt = now.AddMinutes(i),
                Result = JsonSerializer.Serialize(new { Reference = $"DEMO-{i:D2}", Service = "Test", Quoted = 0,
                    Raw = "private body", LocalStart = new DateTime(2027, 1, 5, 13, 0, 0),
                    Routing = new RoutingResult(i == 0 ? null : s.BranchAId, null, i == 0 ? "missing_staff" : null) }) });
        }
        db.GmailMessages.Add(new() { OrganizationId = s.OrganizationId, ConnectionId = id, MessageId = "ignored",
            Status = MessageState.Ignored, ProcessedAt = now.AddDays(1), Result = """{"Reference":"SECRET"}""" });
        await db.SaveChangesAsync();
        var path = $"/api/v1/organizations/{s.OrganizationId}/gmail-connections/{id}/bookings";
        async Task<JsonElement> Get(string query) => (await s.AdminClient.GetFromJsonAsync<JsonElement>(path + query))
            .GetProperty("data");
        var first = await Get("");
        Assert.True(first.GetProperty("hasMore").GetBoolean());
        Assert.Equal("DEMO-21", first.GetProperty("items")[0].GetProperty("reference").GetString());
        Assert.DoesNotContain("private body", first.ToString());
        Assert.DoesNotContain("SECRET", first.ToString());
        Assert.Equal(2, (await Get("?page=2")).GetProperty("items").GetArrayLength());
        var filtered = (await Get("?search=demo-0&status=NeedsReview")).GetProperty("items");
        Assert.Equal(1, filtered.GetArrayLength());
        Assert.Equal("missing_staff", filtered[0].GetProperty("reason").GetString());
        Assert.Equal(0, filtered[0].GetProperty("quoted").GetInt64());
        Assert.Equal(0, (await Get("?search=%25")).GetProperty("items").GetArrayLength());
        Assert.False((await s.AdminClient.GetAsync(path + "?status=Ignored")).IsSuccessStatusCode);
        Assert.False((await s.AdminClient.GetAsync(path + "?page=0")).IsSuccessStatusCode);
    }
}
