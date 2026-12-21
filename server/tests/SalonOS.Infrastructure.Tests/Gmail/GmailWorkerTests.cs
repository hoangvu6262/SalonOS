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
        public async Task<string> ReadAsync(SyncJob job, Func<string, Task<bool>> pending,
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
        var booking = new BookingCandidate(MessageState.Parsed, "TEST-004", DurationMinutes: 90);
        foreach (var email in new[] { "one@example.org", "two@example.org" })
        {
            var id = Guid.NewGuid();
            db.GmailConnections.Add(new GmailConnection { OrganizationId = s.OrganizationId, Id = id,
                Email = email, Status = ConnectionState.Active, NextPoll = DateTimeOffset.UtcNow,
                StartDate = new DateOnly(2026, 1, 1) });
            await db.SaveChangesAsync();
            var job = await queue.ClaimAsync(default);
            Assert.NotNull(job);
            await queue.RecordAsync(job, "first", booking, default);
            await queue.RecordAsync(job, "second", booking with { DurationMinutes = 120 }, default);
            var rows = await db.GmailMessages.Where(x => x.ConnectionId == id).OrderBy(x => x.MessageId).ToListAsync();
            Assert.Equal(MessageState.Parsed, rows[0].Status);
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
}
