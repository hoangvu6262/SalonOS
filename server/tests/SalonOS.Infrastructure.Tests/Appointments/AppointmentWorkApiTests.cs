using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SalonOS.Infrastructure.Persistence;
using SalonOS.Domain.Authorization;
using SalonOS.Infrastructure.Tests.Authorization;
using Xunit;

namespace SalonOS.Infrastructure.Tests.Appointments;

public sealed partial class AppointmentsApiTests
{
    private static async Task<JsonElement> WorkData(HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data");
    }

    private static async Task<(string Url, Guid SourceId, Guid MethodId, long Version)> WorkVisit(AuthorizationScenario s)
    {
        var (employee, service, customer, path) = await SetupBranchAsync(s);
        var root = $"/api/v1/organizations/{s.OrganizationId}";
        var client = s.AdminClient;
        var source = await WorkData(await client.PostAsJsonAsync($"{root}/customer-sources",
            new { name = "Referral", fixedFee = "20", currency = "JPY", percentage = "3", note = "" }));
        var method = await WorkData(await client.PostAsJsonAsync($"{root}/payment-methods",
            new { name = "Card", percentage = "2", note = "" }));
        var sourceId = source.GetProperty("id").GetGuid();
        var visit = await WorkData(await client.PostAsJsonAsync(path, new {
            requestId = Guid.NewGuid(), customerId = customer, employeeId = employee,
            localStart = "2027-01-01T10:00:00", serviceIds = new[] { service },
            confirm = true, bookingSourceId = sourceId
        }));
        return (path + "/" + visit.GetProperty("id").GetGuid(), sourceId,
            method.GetProperty("id").GetGuid(), visit.GetProperty("version").GetInt64());
    }

    [PostgresFact]
    public async Task BookingSourceWithoutPayment()
    {
        await using var s = await AuthorizationScenario.CreateAsync();
        var visit = await WorkVisit(s);
        var saved = await WorkData(await s.AdminClient.GetAsync(visit.Url));
        Assert.Equal(visit.SourceId, saved.GetProperty("bookingSourceId").GetGuid());
        Assert.Equal("confirmed", saved.GetProperty("status").GetString());
        Assert.False(saved.TryGetProperty("payments", out _));
    }

    [PostgresFact]
    public async Task WorkAccessBoundary()
    {
        await using var s = await AuthorizationScenario.CreateAsync();
        var visit = await WorkVisit(s);
        var path = visit.Url + "/work";
        var empty = await WorkData(await s.AdminClient.GetAsync(path));
        Assert.Empty(empty.GetProperty("revisions").EnumerateArray());
        Assert.True(empty.GetProperty("canManage").GetBoolean());
        Assert.Equal(HttpStatusCode.NotFound, (await s.AdminClient.GetAsync(
            path.Replace(s.BranchAId.ToString(), Guid.NewGuid().ToString()))).StatusCode);
        Assert.True((await s.MemberClient.GetAsync(path + "/history")).IsSuccessStatusCode);
        var otherBranch = path.Replace(s.BranchAId.ToString(), s.BranchBId.ToString());
        Assert.Equal(HttpStatusCode.Forbidden, (await s.MemberClient.GetAsync(otherBranch + "/history")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await s.MemberClient.GetAsync(otherBranch)).StatusCode);
    }

    [PostgresFact]
    public async Task WorkReplayAndRevision()
    {
        await using var s = await AuthorizationScenario.CreateAsync();
        var v = await WorkVisit(s);
        var path = v.Url + "/work";
        var client = s.AdminClient;
        var first = new {
            requestId = Guid.NewGuid(), expectedVersion = v.Version, expectedRevision = (long?)null,
            bookingSourceId = v.SourceId, currency = "JPY", points = "1000", discount = "500",
            payments = new[] { new { methodId = v.MethodId, amount = "7000" } }
        };
        var replies = await Task.WhenAll(client.PostAsJsonAsync(path, first), client.PostAsJsonAsync(path, first));
        foreach (var reply in replies)
            Assert.Equal(1L, (await WorkData(reply)).GetProperty("revision").GetInt64());
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync(path, first with { points = "2" })).StatusCode);
        var method = $"/api/v1/organizations/{s.OrganizationId}/payment-methods/{v.MethodId}";
        (await client.PutAsJsonAsync(method, new { name = "Updated", percentage = "4", note = "", expectedVersion = 1 }))
            .EnsureSuccessStatusCode();
        var sourceUrl = $"/api/v1/organizations/{s.OrganizationId}/customer-sources/{v.SourceId}";
        await WorkData(await client.PutAsJsonAsync(sourceUrl, new
        {
            name = "Online", fixedFee = "99", currency = "USD", percentage = "5", note = "", expectedVersion = 1
        }));
        await WorkData(await client.PostAsJsonAsync(sourceUrl + "/deactivate", new { expectedVersion = 2 }));
        await WorkData(await client.PostAsJsonAsync(method + "/deactivate", new { expectedVersion = 2 }));
        var edit = first with { requestId = Guid.NewGuid(), expectedRevision = 1L, points = "1500" };
        var edits = await Task.WhenAll(client.PostAsJsonAsync(path + "/revisions", edit),
            client.PostAsJsonAsync(path + "/revisions", edit with { requestId = Guid.NewGuid() }));
        Assert.Single(edits, r => r.IsSuccessStatusCode);
        Assert.Single(edits, r => r.StatusCode == HttpStatusCode.Conflict);
        var rows = (await WorkData(await client.GetAsync(path + "/history"))).GetProperty("revisions");
        Assert.Equal(2, rows.GetArrayLength());
        Assert.Equal("8500", rows[0].GetProperty("sampleGross").GetString());
        Assert.Equal("8000", rows[1].GetProperty("sampleGross").GetString());
        var source = rows[0].GetProperty("source");
        Assert.Equal("Referral", source.GetProperty("name").GetString());
        Assert.Equal("20", source.GetProperty("fixedFee").GetString());
        Assert.Equal("JPY", source.GetProperty("currency").GetString());
        Assert.Equal("3", source.GetProperty("percentage").GetString());
        Assert.Equal("Card", rows[0].GetProperty("payments")[0].GetProperty("methodName").GetString());
        Assert.Equal("2", rows[0].GetProperty("payments")[0].GetProperty("methodPercentage").GetString());
        Assert.Single((await WorkData(await client.GetAsync(path))).GetProperty("revisions").EnumerateArray());
    }

    [PostgresFact]
    public async Task WorkMixedMethods()
    {
        await using var s = await AuthorizationScenario.CreateAsync();
        await using var other = await AuthorizationScenario.CreateAsync();
        var v = await WorkVisit(s);
        var client = s.AdminClient;
        var path = v.Url + "/work";
        async Task<Guid> Cash(AuthorizationScenario owner)
        {
            var result = await WorkData(await owner.AdminClient.PostAsJsonAsync(
                $"/api/v1/organizations/{owner.OrganizationId}/payment-methods",
                new { name = "Cash", percentage = "0", note = "" }));
            return result.GetProperty("id").GetGuid();
        }
        object Split(Guid method) => new {
            requestId = Guid.NewGuid(), expectedVersion = v.Version, bookingSourceId = v.SourceId,
            currency = "JPY", points = "1000", discount = "500",
            payments = new[] { new { methodId = v.MethodId, amount = "4000" },
                               new { methodId = method, amount = "3000" } }
        };
        var foreign = await Cash(other);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(path, Split(foreign))).StatusCode);
        Assert.Empty((await WorkData(await client.GetAsync(path))).GetProperty("revisions").EnumerateArray());
        var cash = await Cash(s);
        await WorkData(await client.PostAsJsonAsync(path, Split(cash)));
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync(path, Split(cash))).StatusCode);
        var row = (await WorkData(await client.GetAsync(path))).GetProperty("revisions")[0];
        Assert.Equal(2, row.GetProperty("payments").GetArrayLength());
        Assert.Equal("8000", row.GetProperty("sampleGross").GetString());

        await using var scope = s.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SalonOSDbContext>();
        var forbidden = await Assert.ThrowsAsync<Npgsql.PostgresException>(() =>
            db.Database.ExecuteSqlInterpolatedAsync($"""
                UPDATE public.work_payments SET method_id = {foreign}
                WHERE organization_id = {s.OrganizationId} AND branch_id = {s.BranchAId}
                """));
        Assert.Equal(Npgsql.PostgresErrorCodes.ForeignKeyViolation, forbidden.SqlState);
    }

    [PostgresFact]
    public async Task AssignedEmployeeLosesAccessAfterManagerReassignsPendingWork()
    {
        await using var s = await AuthorizationScenario.CreateAsync();
        var (first, second, service, customer, path, staff) = await AppointmentViewsApiTests.SetupScenarioAsync(s,
            permissions: [PermissionCodes.AppointmentsTasksViewOwn, PermissionCodes.AppointmentsTasksUpdateAssignedTask,
                PermissionCodes.CatalogsView]);
        var admin = s.AdminClient;
        var root = $"/api/v1/organizations/{s.OrganizationId}";
        var source = await WorkData(await admin.PostAsJsonAsync($"{root}/customer-sources",
            new { name = "Web", fixedFee = "0", percentage = "0", note = "" }));
        var visit = await WorkData(await admin.PostAsJsonAsync(path, new
        {
            requestId = Guid.NewGuid(), customerId = customer, employeeId = first,
            localStart = "2027-01-01T10:00:00", serviceIds = new[] { service }, confirm = true
        }));
        var url = path + "/" + visit.GetProperty("id").GetGuid();
        var work = url + "/work";
        var draft = new
        {
            requestId = Guid.NewGuid(), expectedVersion = 1, bookingSourceId = source.GetProperty("id").GetGuid(),
            currency = "JPY", points = "120", discount = "0", payments = Array.Empty<object>()
        };
        Assert.Equal(HttpStatusCode.BadRequest, (await staff.PostAsJsonAsync(work, draft with { points = "0" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await staff.PostAsJsonAsync(work, draft with { points = "1.00001" })).StatusCode);
        await WorkData(await staff.PostAsJsonAsync(work, draft));
        var own = await WorkData(await staff.GetAsync(work));
        Assert.False(own.GetProperty("canManage").GetBoolean());
        Assert.Equal(HttpStatusCode.Forbidden, (await staff.GetAsync(work + "/history")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await staff.PostAsJsonAsync(work + "/revisions", draft)).StatusCode);
        var updated = await WorkData(await admin.GetAsync(url));
        var version = updated.GetProperty("version").GetInt64();
        Assert.Equal(draft.bookingSourceId, updated.GetProperty("bookingSourceId").GetGuid());
        var assignment = new { requestId = Guid.NewGuid(), expectedVersion = version, expectedRevision = 1, employeeId = second };
        await WorkData(await admin.PostAsJsonAsync(url + "/assign", assignment));
        Assert.Equal(HttpStatusCode.NotFound, (await staff.GetAsync(work)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await staff.PostAsJsonAsync(work, draft)).StatusCode);
        var history = (await WorkData(await admin.GetAsync(work + "/history"))).GetProperty("revisions");
        Assert.Equal(2, history.GetArrayLength());
        Assert.Equal(first, history[1].GetProperty("employeeId").GetGuid());
        Assert.Equal(second, history[0].GetProperty("employeeId").GetGuid());
        Assert.NotEqual(history[0].GetProperty("actorMemberId").GetGuid(), history[1].GetProperty("actorMemberId").GetGuid());
        await WorkData(await admin.PutAsJsonAsync($"{root}/features/catalogs", new { isEnabled = false, expectedVersion = 1 }));
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.GetAsync(work)).StatusCode);
        var redacted = await WorkData(await admin.GetAsync(url));
        Assert.False(redacted.TryGetProperty("bookingSourceId", out var id) && id.ValueKind == JsonValueKind.String);
    }

    [PostgresFact]
    public async Task PendingWorkMove()
    {
        await using var s = await AuthorizationScenario.CreateAsync();
        var v = await WorkVisit(s);
        var client = s.AdminClient;
        await WorkData(await client.PostAsJsonAsync(v.Url + "/work", new {
            requestId = Guid.NewGuid(), expectedVersion = v.Version, bookingSourceId = v.SourceId,
            currency = "JPY", points = "5000", discount = "0", payments = Array.Empty<object>()
        }));
        var move = new { expectedVersion = v.Version, localStart = "2027-01-01T11:00:00" };
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync(v.Url + "/move", move)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync(v.Url + "/cancel",
            new { expectedVersion = v.Version })).StatusCode);
        var change = new { move.expectedVersion, move.localStart, requestId = Guid.NewGuid(), expectedRevision = 1 };
        await WorkData(await client.PostAsJsonAsync(v.Url + "/move", change));
        await WorkData(await client.PostAsJsonAsync(v.Url + "/move", change));
        var rows = (await WorkData(await client.GetAsync(v.Url + "/work/history"))).GetProperty("revisions");
        Assert.Equal(2, rows.GetArrayLength());
        Assert.NotEqual(rows[0].GetProperty("startAt").GetString(), rows[1].GetProperty("startAt").GetString());
        Assert.Equal("5000", rows[0].GetProperty("sampleGross").GetString());
        Assert.Empty(rows[0].GetProperty("payments").EnumerateArray());
    }
}
