using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using SalonOS.Infrastructure.Persistence;
using SalonOS.Infrastructure.Tests.Authorization;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Configuration;
using SalonOS.Application.Gmail.ProcessInbox;
using SalonOS.Domain.Gmail;
using SalonOS.Infrastructure.Gmail;
using Xunit;

namespace SalonOS.Infrastructure.Tests.Gmail;

[Collection("Gmail queue")]
public sealed class GmailReaderTests
{
    private sealed class SyntheticEvidence(bool verified) : ISalonBoardEvidence
    {
        public bool AcceptsOriginal(System.Text.Json.JsonElement metadata) => verified;
    }

    private sealed class Transport : HttpMessageHandler
    {
        public bool Forward;
        public string Sender = "sample@salonboard.com";
        public bool Promotion;
        public int Watches;
        public int Bodies;
        public string? Search;
        public bool UsedHistory;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var uri = request.RequestUri!;
            var query = QueryHelpers.ParseQuery(uri.Query);
            var path = uri.Segments.Last();
            if (path == "messages") Search = query["q"];
            if (path == "watch") Watches++;
            if (path == "history")
            {
                UsedHistory = true;
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
            }
            query.TryGetValue("format", out var format);
            if (format == "full") Bodies++;
            object data = path switch
            {
                "token" => new { access_token = "simulated" },
                "watch" => new { expiration = DateTimeOffset.UtcNow.AddDays(7).ToUnixTimeMilliseconds().ToString(), historyId = "100" },
                "profile" => new { historyId = "new" },
                "messages" when !query.ContainsKey("pageToken") => new { messages = new[] { new { id = "skip" } }, nextPageToken = "second" },
                "messages" => new { messages = new[] { new { id = "booking" } } },
                _ when format == "metadata" => new { internalDate = "1800000000000", payload = new { headers = new[] {
                    new { name = "From", value = path == "skip" ? "sender@example.org" : Sender },
                    new { name = "Subject", value = Forward ? "Fwd: 予約連絡" : Promotion ? "広告 予約" : "【ポイント利用明日】予約連絡" } } } },
                "skip" => new { payload = new { mimeType = "text/plain",
                    body = new { data = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(
                        (Forward ? "---------- Thư đã chuyển tiếp ---------\n" : "") + "予約番号：TEST-001\n来店日時：2027年1月5日(火) 13:00\n所要時間目安：1時間30分\nメニュー：ジェルネイル")) } } },
                "booking" => new { payload = new { mimeType = "text/plain",
                    body = new { data = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes("テスト店 様\nHOT PEPPER Beauty「SALON BOARD」にお客様から\n◇ご予約内容\n■予約番号\nTEST-02\n■来店日時\n2027年1月5日 13:00\n所要時間目安：90分\nメニュー：Test\n指名スタッフ：指名なし")) } } },
                _ => throw new InvalidOperationException()
            };
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(data) });
        }
    }

    [Theory]
    [InlineData("予約番号：TEST-01\n来店日時：2027年1月1日 13:00")]
    [InlineData("Forwarded message\nHOT PEPPER Beauty「SALON BOARD」\n◇ご予約内容\n■予約番号\nTEST\n■来店日時\n2027年1月1日 13:00")]
    public void RejectsUnrelatedAndQuotedBodies(string text)
    {
        var data = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(text));
        var payload = System.Text.Json.JsonSerializer.SerializeToElement(new { mimeType = "text/plain", body = new { data } });
        Assert.Equal(MessageState.Ignored, GmailReader.ParsePayload(payload, requireOriginal: true).Status);
    }

    [Fact]
    public async Task WatchIsRegisteredAndUnexpiredWatchIsReused()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Gmail:ClientId"] = "sample", ["Gmail:ClientSecret"] = "sample", ["Gmail:RedirectUri"] = "https://example.org/"
        }).Build();
        var transport = new Transport();
        using var client = new HttpClient(transport);
        var google = new GoogleOAuthClient(config, new GmailProtection(new EphemeralDataProtectionProvider()), TimeProvider.System, client);
        var reader = new GmailReader(google, config,
            new Microsoft.Extensions.Hosting.Internal.HostingEnvironment { EnvironmentName = "Production" },
            new SalonOS.Application.Gmail.SyncSettings(Topic: "projects/sample/topics/gmail"));
        var job = new SyncJob(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1, "sample",
            new DateOnly(2026, 1, 1), "Asia/Tokyo", null);
        await reader.ReadAsync(job, _ => Task.FromResult(false), (_, _) => Task.CompletedTask, default);
        Assert.Equal(1, transport.Watches);
        Assert.Null(transport.Search);
        Assert.Equal(0, transport.Bodies);
        Assert.NotNull(job.RenewedWatchExpiresAt);
        await reader.ReadAsync(job with { WatchExpiresAt = job.RenewedWatchExpiresAt },
            _ => Task.FromResult(false), (_, _) => Task.CompletedTask, default);
        Assert.Equal(1, transport.Watches);
    }

    [Theory]
    [InlineData("Production", "sender@example.org", false)]
    [InlineData("Development", "", false)]
    [InlineData("Development", "sender@example.org OR from:other@example.org", false)]
    [InlineData("Development", "Sender@example.org", true)]
    [InlineData("Development", "sender@example.org", true, true)]
    [InlineData("Production", "sender@example.org", false, true)]
    public async Task ExpiredCursorRecoversWithScopedSenderFilter(string environment, string sender, bool allowed, bool forward = false)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Gmail:TestSender"] = sender,
            ["Gmail:ClientId"] = "sample", ["Gmail:ClientSecret"] = "sample", ["Gmail:RedirectUri"] = "https://example.org/"
        }).Build();
        var transport = new Transport { Forward = forward };
        using var client = new HttpClient(transport);
        var google = new GoogleOAuthClient(config, new GmailProtection(new EphemeralDataProtectionProvider()), TimeProvider.System, client);
        var reader = new GmailReader(google, config,
            new Microsoft.Extensions.Hosting.Internal.HostingEnvironment { EnvironmentName = environment }, evidence: new SyntheticEvidence(true));
        var job = new SyncJob(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1, "sample",
            new DateOnly(2026, 1, 1), "Asia/Tokyo", "expired") { SalonBoardSourceId = Guid.NewGuid() };
        var recorded = new List<BookingCandidate>();
        var cursor = await reader.ReadAsync(job, _ => Task.FromResult(true),
            (_, item) => { recorded.Add(item); return Task.CompletedTask; }, default);
        Assert.True(transport.UsedHistory);
        Assert.Equal("new", cursor);
        Assert.Contains("from:" + SalonBoardMailPolicy.Sender, transport.Search);
        Assert.Equal(allowed, transport.Search!.Contains("example.org"));
        Assert.Equal(allowed ? 1 : 0, transport.Bodies);
        if (allowed) Assert.Equal("TEST-001", Assert.Single(recorded, r => r.Status == MessageState.Parsed).Reference);
        else Assert.Empty(recorded);
    }

    [PostgresFact]
    public async Task VerifiedSharedInboxResolvesConfiguredSalonGreeting()
    {
        using var client = new HttpClient(new Transport { Sender = SalonBoardMailPolicy.Sender });
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Gmail:ClientId"] = "sample", ["Gmail:ClientSecret"] = "sample", ["Gmail:RedirectUri"] = "https://example.org/"
        }).Build();
        var google = new GoogleOAuthClient(config, new GmailProtection(new EphemeralDataProtectionProvider()), TimeProvider.System, client);
        var reader = new GmailReader(google, config,
            new Microsoft.Extensions.Hosting.Internal.HostingEnvironment { EnvironmentName = "Production" },
            evidence: new SyntheticEvidence(true));
        await using var s = await AuthorizationScenario.CreateAsync(services => services.AddSingleton<IMailReader>(reader));
        await using var scope = s.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SalonOSDbContext>();
        var keys = scope.ServiceProvider.GetRequiredService<GmailProtection>();
        var id = Guid.NewGuid();
        db.GmailConnections.Add(new() { OrganizationId = s.OrganizationId, Id = id, Email = "verified@example.org",
            Status = ConnectionState.Active, StartDate = new(2026, 1, 1), NextPoll = DateTimeOffset.UtcNow });
        db.GmailCredentials.Add(new() { OrganizationId = s.OrganizationId, ConnectionId = id,
            ProtectedToken = keys.Seal(s.OrganizationId, id, "fake") });
        var source = GmailTestSource.Add(db, s, id);
        await GmailTestSource.AddComboAsync(db, s, id);
        await db.SaveChangesAsync();
        await db.GmailBranchMappings.Where(x => x.ConnectionId == id)
            .ExecuteUpdateAsync(u => u.SetProperty(x => x.SalonName, "テスト店"));
        var handler = scope.ServiceProvider.GetRequiredService<ProcessInboxHandler>();
        Assert.True(await handler.HandleAsync(default));
        var message = await db.GmailMessages.SingleAsync(m => m.ConnectionId == id);
        var result = System.Text.Json.JsonSerializer.Deserialize<BookingCandidate>(message.Result!)!;
        Assert.Equal(source, result.CustomerSourceId);
        Assert.Equal(s.BranchAId, result.Routing!.BranchId);
        Assert.Null(result.Routing.EmployeeId);
        Assert.Equal(MessageState.Parsed, message.Status);
        Assert.Equal("new", (await db.GmailConnections.AsNoTracking().SingleAsync(x => x.Id == id)).Checkpoint);
    }

    [Theory]
    [InlineData(true, false, false, 1)]
    [InlineData(false, false, false, 0)]
    [InlineData(true, true, false, 0)]
    [InlineData(true, false, true, 0)]
    public async Task RequiresTrustedOriginalAndTemplate(bool verified, bool forward, bool promotion, int bodies)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Gmail:ClientId"] = "sample", ["Gmail:ClientSecret"] = "sample", ["Gmail:RedirectUri"] = "https://example.org/"
        }).Build();
        var transport = new Transport { Sender = SalonBoardMailPolicy.Sender, Forward = forward, Promotion = promotion };
        using var client = new HttpClient(transport);
        var google = new GoogleOAuthClient(config, new GmailProtection(new EphemeralDataProtectionProvider()), TimeProvider.System, client);
        var reader = new GmailReader(google, config,
            new Microsoft.Extensions.Hosting.Internal.HostingEnvironment { EnvironmentName = "Production" },
            evidence: new SyntheticEvidence(verified));
        var job = new SyncJob(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1, "sample",
            new(2026, 1, 1), null, null) { SalonBoardSourceId = Guid.NewGuid() };
        var items = new List<BookingCandidate>();
        await reader.ReadAsync(job, _ => Task.FromResult(true), (_, item) => { items.Add(item); return Task.CompletedTask; }, default);
        Assert.Equal(bodies, transport.Bodies);
        Assert.Equal(bodies, items.Count);
        if (verified && !promotion && !forward) Assert.Equal(MessageState.Parsed, items.Single().Status);
    }
}
