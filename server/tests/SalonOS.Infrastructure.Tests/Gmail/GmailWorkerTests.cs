using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using SalonOS.Application.Gmail;
using SalonOS.Application.Gmail.ProcessInbox;
using SalonOS.Domain.Gmail;
using SalonOS.Infrastructure.Gmail;
using SalonOS.Infrastructure.Persistence;
using SalonOS.Infrastructure.Persistence.Entities.Gmail;
using SalonOS.Infrastructure.Tests.Authorization;
using Xunit;

namespace SalonOS.Infrastructure.Tests.Gmail;

[Collection("Gmail queue")]
public class GmailWorkerTests
{
    [PostgresFact]
    public async Task AliasUsesVisitDayAndInactiveSourceStopsTheRun()
    {
        await using var s = await AuthorizationScenario.CreateAsync();
        await using var scope = s.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SalonOSDbContext>();
        var queue = scope.ServiceProvider.GetRequiredService<ISyncQueue>();
        var member = await s.AddDirectoryMemberAsync(true);
        var employee = Guid.NewGuid();
        var id = Guid.NewGuid();
        db.Employees.Add(new(s.OrganizationId, employee, member.MemberId, "EMP", "Example", "",
            new(2025, 1, 1), null, 1));
        db.EmployeeBranchAssignments.Add(new(s.OrganizationId, Guid.NewGuid(), employee, s.BranchAId,
            new(2025, 1, 1), new(2027, 1, 1)));
        db.GmailConnections.Add(new() { OrganizationId = s.OrganizationId, Id = id, Email = "staff@example.org",
            Status = ConnectionState.Active, StartDate = new(2026, 1, 1), NextPoll = DateTimeOffset.UtcNow });
        var source = GmailTestSource.Add(db, s, id);
        await GmailTestSource.AddComboAsync(db, s, id, employee);
        db.GmailStaffAliases.Add(new() { OrganizationId = s.OrganizationId, ConnectionId = id,
            Provider = SalonBoardMailPolicy.Code, EmployeeId = employee, Alias = "Ａ", NormalizedAlias = "A" });
        await db.SaveChangesAsync();
        var job = await queue.ClaimAsync(default);
        Assert.NotNull(job);
        var booking = new BookingCandidate(MessageState.Parsed, "REF1", new DateTime(2027, 1, 1, 10, 0, 0),
            90, "Test", "A");
        await queue.RecordAsync(job, "one", booking, default);
        await queue.RecordAsync(job, "two", booking with { Reference = "REF2", LocalStart = booking.LocalStart!.Value.AddDays(1) }, default);
        var rows = await db.GmailMessages.Where(x => x.ConnectionId == id).OrderBy(x => x.MessageId).ToArrayAsync();
        var first = System.Text.Json.JsonSerializer.Deserialize<BookingCandidate>(rows[0].Result!)!;
        Assert.Equal(MessageState.Parsed, first.Status);
        Assert.Equal(employee, first.Routing!.EmployeeId);
        Assert.Equal(s.BranchAId, first.Routing.BranchId);
        Assert.Equal(MessageState.NeedsReview, rows[1].Status);
        await db.CustomerSources.Where(x => x.OrganizationId == s.OrganizationId && x.Id == source)
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.IsActive, false));
        await Assert.ThrowsAsync<LeaseLostException>(() => queue.RecordAsync(job, "three", booking, default));
        await queue.FinishAsync(job, "later", null, default);
        Assert.Null((await db.GmailConnections.AsNoTracking().SingleAsync(x => x.Id == id)).Checkpoint);
        Assert.Equal(2, await db.GmailMessages.CountAsync(x => x.ConnectionId == id));
    }

    [PostgresFact]
    public async Task UnconfiguredInboxRejectsWrites()
    {
        await using var s = await AuthorizationScenario.CreateAsync();
        await using var scope = s.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SalonOSDbContext>();
        var queue = scope.ServiceProvider.GetRequiredService<ISyncQueue>();
        var id = Guid.NewGuid();
        db.GmailConnections.Add(new() { OrganizationId = s.OrganizationId, Id = id, Email = "empty@example.org",
            Status = ConnectionState.Active, StartDate = new(2026, 1, 1), NextPoll = DateTimeOffset.UtcNow });
        await db.SaveChangesAsync();
        var job = await queue.ClaimAsync(default);
        Assert.NotNull(job);
        await Assert.ThrowsAsync<LeaseLostException>(() =>
            queue.RecordAsync(job, "late", new(MessageState.Parsed, "TEST-1"), default));
        Assert.False(await db.GmailMessages.AnyAsync(m => m.ConnectionId == id));
    }

    [PostgresFact]
    public async Task ChangingSourceInvalidatesInFlightCandidates()
    {
        await using var s = await AuthorizationScenario.CreateAsync();
        await using var scope = s.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SalonOSDbContext>();
        var queue = scope.ServiceProvider.GetRequiredService<ISyncQueue>();
        var id = Guid.NewGuid();
        db.GmailConnections.Add(new() { OrganizationId = s.OrganizationId, Id = id, Email = "late@example.org",
            Status = ConnectionState.Active, StartDate = new(2026, 1, 1), NextPoll = DateTimeOffset.UtcNow });
        var source = GmailTestSource.Add(db, s, id);
        await db.SaveChangesAsync();
        var job = await queue.ClaimAsync(default);
        Assert.NotNull(job);
        Assert.Equal(source, job.SalonBoardSourceId);
        await using var other = s.Services.CreateAsyncScope();
        var store = other.ServiceProvider.GetRequiredService<IGmailRoutingStore>();
        var off = new RoutingEdit(job.Version, [new(SalonBoardMailPolicy.Code, source, false, [], [])]);
        Assert.True((await store.ReplaceAsync(new(new(s.OrganizationId, null), true, true), id, off, default)).IsSuccess);
        await Assert.ThrowsAsync<LeaseLostException>(() =>
            queue.RecordAsync(job, "late", new(MessageState.Parsed, "TEST-1"), default));
        await queue.FinishAsync(job, "later", null, default);
        Assert.False(await db.GmailMessages.AnyAsync(m => m.ConnectionId == id));
        Assert.False(await db.Notifications.AnyAsync(n => n.OrganizationId == s.OrganizationId));
        Assert.Null((await db.GmailConnections.AsNoTracking().SingleAsync(x => x.Id == id)).Checkpoint);
    }

    [Fact]
    public void ReadsPlainMimePartAndKeepsNamedRequest()
    {
        var text = "予約番号：TEST-03\n来店日時：2027年2月1日 10:30\nメニュー：ネイル\n所要時間目安：150分\n指名スタッフ：Test";
        var data = Microsoft.AspNetCore.WebUtilities.WebEncoders.Base64UrlEncode(System.Text.Encoding.UTF8.GetBytes(text));
        var payload = System.Text.Json.JsonSerializer.SerializeToElement(new { mimeType = "multipart/alternative",
            parts = new[] { new { mimeType = "text/plain", body = new { data } } } });
        var parsed = GmailReader.ParsePayload(payload);
        Assert.Equal("Test", parsed.Employee);
        Assert.False(parsed.NoPreference);
    }

    private sealed class Reader : IMailReader
    {
        public bool Revoked;
        public int Reads;
        public async Task<string?> ReadAsync(SyncJob job, Func<string, Task<bool>> pending,
            Func<string, BookingCandidate, Task> record, CancellationToken ct)
        {
            if (Revoked) throw new GoogleFailure(GoogleFailure.Revoked);
            if (await pending("same-id"))
            {
                Reads++;
                await record("same-id", new(MessageState.NeedsReview));
            }
            return "next";
        }
    }

    [PostgresFact]
    public async Task RepeatedReferenceOnlyFlagsTheSameInboxAndRetainsChangedDetails()
    {
        await using var s = await AuthorizationScenario.CreateAsync();
        await using var scope = s.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SalonOSDbContext>();
        var queue = scope.ServiceProvider.GetRequiredService<ISyncQueue>();
        var booking = new BookingCandidate(MessageState.Parsed, "TEST-004", new DateTime(2027, 1, 1, 13, 0, 0),
            90, Service: "Test", NoPreference: true, SalonName: "A店");
        foreach (var email in new[] { "one@example.org", "two@example.org" })
        {
            var id = Guid.NewGuid();
            db.GmailConnections.Add(new GmailConnection { OrganizationId = s.OrganizationId, Id = id,
                Email = email, Status = ConnectionState.Active, NextPoll = DateTimeOffset.UtcNow,
                StartDate = new DateOnly(2026, 1, 1) });
            GmailTestSource.Add(db, s, id);
            await GmailTestSource.AddComboAsync(db, s, id);
            await db.SaveChangesAsync();
            var job = await queue.ClaimAsync(default);
            Assert.NotNull(job);
            await queue.RecordAsync(job, "first", booking, default);
            await queue.RecordAsync(job, "second", booking with { DurationMinutes = 120 }, default);
            var rows = await db.GmailMessages.Where(x => x.ConnectionId == id).OrderBy(x => x.MessageId).ToListAsync();
            Assert.Equal(MessageState.Parsed, rows[0].Status);
            var routed = System.Text.Json.JsonSerializer.Deserialize<BookingCandidate>(rows[0].Result!)!;
            Assert.Equal(s.BranchAId, routed.Routing!.BranchId);
            Assert.NotNull(routed.StartUtc);
            Assert.Equal(MessageState.NeedsReview, rows[1].Status);
            Assert.Equal(120, System.Text.Json.JsonSerializer.Deserialize<BookingCandidate>(rows[1].Result!)!.DurationMinutes);
            await queue.FinishAsync(job, "done", null, default);
        }
    }

    [PostgresFact]
    public async Task DisablingDuringReadInvalidatesClaimAndStopsWrites()
    {
        await using var s = await AuthorizationScenario.CreateAsync();
        await using var scope = s.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SalonOSDbContext>();
        var queue = scope.ServiceProvider.GetRequiredService<ISyncQueue>();
        var id = Guid.NewGuid();
        db.GmailConnections.Add(new GmailConnection { OrganizationId = s.OrganizationId, Id = id,
            Email = "paused@example.org", Status = ConnectionState.Active,
            NextPoll = DateTimeOffset.UtcNow, StartDate = new DateOnly(2026, 1, 1) });
        await db.SaveChangesAsync();
        var job = await queue.ClaimAsync(default);
        Assert.NotNull(job);
        var store = scope.ServiceProvider.GetRequiredService<IGmailStore>();
        var paused = await store.ChangeAsync(new(s.OrganizationId, null), id, 1, ConnectionAction.Disable, default);
        Assert.True(paused.Applied);
        await Assert.ThrowsAsync<LeaseLostException>(() => queue.RecordAsync(job, "late", new(MessageState.Parsed), default));
        await queue.FinishAsync(job, "late", null, default);
        Assert.False(await db.GmailMessages.AnyAsync(x => x.ConnectionId == id));
        Assert.Null((await db.GmailConnections.AsNoTracking().SingleAsync(x => x.Id == id)).Checkpoint);
    }

    [PostgresFact]
    public async Task ReplaySkipsRecordedMessageAndRevocationStopsPolling()
    {
        var reader = new Reader();
        await using var s = await AuthorizationScenario.CreateAsync(services => services.AddSingleton<IMailReader>(reader));
        await using var scope = s.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SalonOSDbContext>();
        var keys = scope.ServiceProvider.GetRequiredService<GmailProtection>();
        var id = Guid.NewGuid();
        db.GmailConnections.Add(new GmailConnection { OrganizationId = s.OrganizationId, Id = id, Email = "fake@example.org",
            Status = ConnectionState.Active, StartDate = new DateOnly(2026, 1, 1), NextPoll = DateTimeOffset.UtcNow });
        GmailTestSource.Add(db, s, id);
        db.GmailCredentials.Add(new GmailCredential { OrganizationId = s.OrganizationId, ConnectionId = id,
            ProtectedToken = keys.Seal(s.OrganizationId, id, "fake") });
        await db.SaveChangesAsync();
        for (var i = 0; i < 3; i++)
        {
            reader.Revoked = i == 2;
            await db.GmailConnections.Where(x => x.Id == id).ExecuteUpdateAsync(u => u.SetProperty(x => x.NextPoll, DateTimeOffset.UtcNow));
            await using var worker = s.Services.CreateAsyncScope();
            await worker.ServiceProvider.GetRequiredService<ProcessInboxHandler>().HandleAsync(default);
        }
        Assert.Equal(1, reader.Reads);
        var inbox = await db.GmailConnections.AsNoTracking().SingleAsync(x => x.Id == id);
        Assert.Equal("next", inbox.Checkpoint);
        Assert.Equal(ConnectionState.ReconnectRequired, inbox.Status);
    }

    [PostgresFact]
    public async Task CorrectMappingAndResolveNewMailWithoutReplayingTheReview()
    {
        await using var s = await AuthorizationScenario.CreateAsync();
        await using var scope = s.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SalonOSDbContext>();
        var queue = scope.ServiceProvider.GetRequiredService<ISyncQueue>();
        var inbox = Guid.NewGuid();
        db.GmailConnections.Add(new() { OrganizationId = s.OrganizationId, Id = inbox, Email = "combo@example.org",
            Status = ConnectionState.Active, StartDate = new(2026, 1, 1), NextPoll = DateTimeOffset.UtcNow });
        var source = GmailTestSource.Add(db, s, inbox);
        var services = await GmailTestSource.AddComboAsync(db, s, inbox);
        await db.SaveChangesAsync();
        var first = await queue.ClaimAsync(default);
        Assert.NotNull(first);
        var mail = new BookingCandidate(MessageState.NeedsReview, "COMBO-1", new(2027, 1, 1, 10, 0, 0),
            Service: "Ｇｅｌ＋Ａｒｔ", NoPreference: true, SalonName: "A店", CanResolveDuration: true);
        await queue.RecordAsync(first, "1", mail, default);
        var url = $"/api/v1/organizations/{s.OrganizationId}/gmail-connections/{inbox}/routing";
        RoutingEdit Edit(long version, ServiceRule[]? mappings) => new(version, [new(SalonBoardMailPolicy.Code,
            source, true, [new(s.BranchAId, null, "A店", null)], [], mappings)]);
        var rule = new ServiceRule(s.BranchAId, "Gel+Art", services);
        Assert.Equal(HttpStatusCode.BadRequest, (await s.AdminClient.PutAsJsonAsync(url,
            Edit(1, [rule, rule with { Label = mail.Service! }]))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await s.AdminClient.PutAsJsonAsync(url,
            Edit(1, [rule with { BranchId = s.BranchBId }]))).StatusCode);
        (await s.AdminClient.PutAsJsonAsync(url, Edit(1, [rule]))).EnsureSuccessStatusCode();
        (await s.AdminClient.PutAsJsonAsync(url, Edit(2, null))).EnsureSuccessStatusCode();
        var response = await s.AdminClient.GetFromJsonAsync<JsonElement>(url);
        var mapping = response.GetProperty("data").GetProperty("edit").GetProperty("sources")[0].GetProperty("services")[0];
        Assert.Equal(2, mapping.GetProperty("serviceIds").GetArrayLength());
        await Assert.ThrowsAsync<LeaseLostException>(() => queue.RecordAsync(first, "stale", mail, default));
        var next = await queue.ClaimAsync(default);
        Assert.NotNull(next);
        await queue.RecordAsync(next, "2", mail with { Reference = "COMBO-2" }, default);
        await db.Services.Where(x => x.OrganizationId == s.OrganizationId && x.Id == services[0])
            .ExecuteUpdateAsync(u => u.SetProperty(x => x.DefaultMinutes, (int?)null));
        await queue.RecordAsync(next, "3", mail with { Reference = "COMBO-3" }, default);
        await queue.RecordAsync(next, "4", mail with { Reference = "COMBO-4", DurationMinutes = 45,
            Status = MessageState.Parsed, CanResolveDuration = false }, default);
        var results = (await db.GmailMessages.Where(m => m.ConnectionId == inbox).OrderBy(m => m.MessageId)
            .Select(m => m.Result).ToArrayAsync()).Select(json => JsonSerializer.Deserialize<BookingCandidate>(json!)!).ToArray();
        Assert.Equal(4, results.Length);
        Assert.Equal("unmapped_service", results[0].Routing!.Reason);
        Assert.Equal(MessageState.Parsed, results[1].Status);
        Assert.Null(results[1].Routing!.EmployeeId);
        Assert.Null(results[1].DurationMinutes);
        Assert.Equal(TimeSpan.FromMinutes(105), results[1].CleanupEndUtc - results[1].StartUtc);
        Assert.Equal("missing_duration", results[2].Routing!.Reason);
        Assert.Equal(TimeSpan.FromMinutes(45), results[3].ServiceEndUtc - results[3].StartUtc);
    }
}
