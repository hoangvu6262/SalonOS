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

public sealed class GmailReaderTests
{
    private sealed class Transport : HttpMessageHandler
    {
        public bool Forward;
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
                    new { name = "From", value = path == "skip" ? "sender@example.org" : "sample@salonboard.com" },
                    new { name = "Subject", value = Forward ? "Fwd: 予約連絡" : "新規予約" } } } },
                "skip" => new { payload = new { mimeType = "text/plain",
                    body = new { data = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(
                        (Forward ? "---------- Thư đã chuyển tiếp ---------\n" : "") + "予約番号：TEST-001\n来店日時：2027年1月5日(火) 13:00\n所要時間目安：1時間30分\nメニュー：ジェルネイル")) } } },
                "booking" => new { payload = new { mimeType = "text/plain",
                    body = new { data = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes("予約番号：TEST-02")) } } },
                _ => throw new InvalidOperationException()
            };
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(data) });
        }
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
            new Microsoft.Extensions.Hosting.Internal.HostingEnvironment { EnvironmentName = environment });
        var job = new SyncJob(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1, "sample",
            new DateOnly(2026, 1, 1), "Asia/Tokyo", "expired");
        var recorded = new List<BookingCandidate>();
        var cursor = await reader.ReadAsync(job, _ => Task.FromResult(true),
            (_, item) => { recorded.Add(item); return Task.CompletedTask; }, default);
        Assert.True(transport.UsedHistory);
        Assert.Equal("new", cursor);
        Assert.Contains("from:salonboard.com", transport.Search);
        Assert.Equal(allowed, transport.Search!.Contains("example.org"));
        Assert.Equal((allowed ? 1 : 0) + (forward ? 0 : 1), transport.Bodies);
        if (allowed) Assert.Equal("TEST-001", Assert.Single(recorded, r => r.Status == MessageState.Parsed).Reference);
        Assert.Equal(forward ? MessageState.Ignored : MessageState.NeedsReview, recorded.Last().Status);
    }
}
