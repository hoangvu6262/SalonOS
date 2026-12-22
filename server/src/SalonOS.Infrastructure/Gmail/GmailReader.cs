using System.Net;
using System.Net.Mail;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Configuration;
using SalonOS.Application.Gmail;
using SalonOS.Application.Gmail.ProcessInbox;
using SalonOS.Domain.Gmail;

namespace SalonOS.Infrastructure.Gmail;

public sealed class GmailReader(GoogleOAuthClient google, IConfiguration config, IHostEnvironment environment, SyncSettings? settings = null, TimeProvider? clock = null,
    ISalonBoardEvidence? evidence = null) : IMailReader
{
    private readonly string? testSender = environment.IsDevelopment()
        ? ValidateTestSender(config["Gmail:TestSender"]) : null;

    private static string? ValidateTestSender(string? address) =>
        MailAddress.TryCreate(address, out var parsed) && parsed.Address == address &&
        Regex.IsMatch(address, @"\A[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\z") ? address : null;

    private const int BodyLimit = 256 * 1024;
    private const int MaxDepth = 8;
    private static readonly TimeSpan SharedBoundaryMargin = TimeSpan.FromDays(1);

    public async Task<string?> ReadAsync(SyncJob job, Func<string, Task<bool>> pending,
        Func<string, BookingCandidate, Task> record, CancellationToken ct)
    {
        var token = await google.RefreshAsync(job.Token!, ct);
        // Renew daily, before the seven-day watch expiration.
        if (settings?.Topic is { Length: > 0 } topic &&
            (job.WatchExpiresAt is null || job.WatchExpiresAt <= (clock ?? TimeProvider.System).GetUtcNow().AddDays(6)))
            job.RenewedWatchExpiresAt = await google.WatchAsync(token, topic, ct);
        if (job.SalonBoardSourceId == null || (testSender == null && evidence == null))
        {
            job.ImportPaused = true;
            return job.Checkpoint;
        }
        var senderQuery = testSender == null ? $"from:{SalonBoardMailPolicy.Sender}"
            : $"{{from:{SalonBoardMailPolicy.Sender} from:{testSender}}}";
        var from = job.Since.ToDateTime(TimeOnly.MinValue);
        var utc = job.Zone == null ? from.Subtract(SharedBoundaryMargin) : TimeZoneInfo.ConvertTimeToUtc(from, TimeZoneInfo.FindSystemTimeZoneById(job.Zone));
        var since = new DateTimeOffset(utc, TimeSpan.Zero).ToUnixTimeSeconds();
        var cursor = job.Checkpoint;
        while (true)
        {
            var initial = cursor == null;
            var baseline = initial ? (await google.GetAsync("profile", token, ct)).GetProperty("historyId").GetString() : null;
            string? page = null;
            do
            {
                var path = initial
                    ? "messages?q=" + Uri.EscapeDataString($"{senderQuery} after:{since - 1}")
                    : "history?historyTypes=messageAdded&startHistoryId=" + Uri.EscapeDataString(cursor!);
                if (page != null) path += "&pageToken=" + Uri.EscapeDataString(page);
                JsonElement batch;
                try { batch = await google.GetAsync(path, token, ct); }
                catch (GoogleFailure e) when (!initial && e.Message == GoogleFailure.Missing)
                {
                    cursor = null;
                    break;
                }
                foreach (var id in Ids(batch, initial))
                {
                    if (!await pending(id)) continue;
                    var message = await CandidateAsync(id, token, since, ct);
                    if (message != null) await record(id, message);
                }
                if (!initial) baseline = batch.GetProperty("historyId").GetString();
                page = batch.TryGetProperty("nextPageToken", out var next) ? next.GetString() : null;
            } while (page != null);
            if (!initial && cursor == null) continue;
            return baseline ?? throw new GoogleFailure(GoogleFailure.Temporary);
        }
    }

    private static IEnumerable<string> Ids(JsonElement batch, bool initial)
    {
        if (!batch.TryGetProperty(initial ? "messages" : "history", out var entries)) yield break;
        foreach (var row in entries.EnumerateArray())
        {
            if (initial) yield return row.GetProperty("id").GetString()!;
            else if (row.TryGetProperty("messagesAdded", out var added))
                foreach (var item in added.EnumerateArray())
                    yield return item.GetProperty("message").GetProperty("id").GetString()!;
        }
    }

    private async Task<BookingCandidate?> CandidateAsync(string id, string token, long since, CancellationToken ct)
    {
        var path = "messages/" + Uri.EscapeDataString(id);
        try
        {
            var meta = await google.GetAsync(path + "?format=metadata&metadataHeaders=From&metadataHeaders=Subject&metadataHeaders=Authentication-Results", token, ct);
            if (!long.TryParse(meta.GetProperty("internalDate").GetString(), out var received) || received / 1000 < since)
                return null;
            var headers = meta.GetProperty("payload").GetProperty("headers").EnumerateArray().ToArray();
            string? Header(string name)
            {
                var values = headers.Where(x => name.Equals(x.GetProperty("name").GetString(), StringComparison.OrdinalIgnoreCase))
                    .Select(x => x.GetProperty("value").GetString()).ToArray();
                return values.Length == 1 ? values[0] : null;
            }
            var from = Header("From");
            if (!MailAddress.TryCreate(from, out var sender) || Header("Subject") is not { } subject) return null;
            var fixture = testSender != null && sender.Address.Equals(testSender, StringComparison.OrdinalIgnoreCase);
            var original = SalonBoardMailPolicy.MatchesSender(from) && SalonBoardMailPolicy.MatchesSubject(subject)
                && evidence?.AcceptsOriginal(meta) == true;
            if (!original && !(fixture && subject.Contains("予約"))) return null;
            var full = await google.GetAsync(path + "?format=full", token, ct);
            return ParsePayload(full.GetProperty("payload"), fixture, requireOriginal: !fixture);
        }
        catch (GoogleFailure e) when (e.Message == GoogleFailure.Missing) { return new(MessageState.Ignored); }
        catch (Exception e) when (e is FormatException or ArgumentException or KeyNotFoundException or RegexMatchTimeoutException or InvalidOperationException)
        { return new(MessageState.Ignored); }
    }

    public static BookingCandidate ParsePayload(JsonElement payload, bool allowForward = false, bool requireOriginal = false)
    {
        var part = Parts(payload, 0).OrderBy(x => x.GetProperty("mimeType").GetString() != "text/plain").FirstOrDefault();
        if (part.ValueKind == JsonValueKind.Undefined) return new(MessageState.Ignored);
        var encoded = part.GetProperty("body").GetProperty("data").GetString();
        if (string.IsNullOrEmpty(encoded) || encoded.Length > BodyLimit) return new(MessageState.Ignored);
        var text = new UTF8Encoding(false, true).GetString(WebEncoders.Base64UrlDecode(encoded));
        if (part.GetProperty("mimeType").GetString() == "text/html")
        {
            if (!allowForward && (text.Contains("<blockquote", StringComparison.OrdinalIgnoreCase) ||
                text.Contains("gmail_quote", StringComparison.OrdinalIgnoreCase))) return new(MessageState.Ignored);
            var timeout = TimeSpan.FromSeconds(1);
            text = Regex.Replace(text, @"<(?:br\b|/p\b|/div\b|/tr\b)[^>]*>", "\n", RegexOptions.IgnoreCase, timeout);
            text = WebUtility.HtmlDecode(Regex.Replace(text, "<[^>]+>", "", RegexOptions.None, timeout));
        }
        if (!allowForward && (text.Contains("Forwarded message", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("Thư đã chuyển tiếp", StringComparison.OrdinalIgnoreCase) || text.Contains("転送メッセージ") ||
            text.Split('\n').Any(line => line.TrimStart().StartsWith('>'))))
            return new(MessageState.Ignored);
        if (!text.Contains("予約番号") || !text.Contains("来店日時")) return new(MessageState.Ignored);
        if (requireOriginal && !SalonBoardParser.HasBookingTemplate(text)) return new(MessageState.Ignored);
        return SalonBoardParser.Parse(text);
    }

    private static IEnumerable<JsonElement> Parts(JsonElement node, int depth)
    {
        if (depth > MaxDepth || node.TryGetProperty("filename", out var name) && !string.IsNullOrEmpty(name.GetString())) yield break;
        var mime = node.GetProperty("mimeType").GetString();
        if (mime is "text/plain" or "text/html" && node.GetProperty("body").TryGetProperty("data", out _))
            yield return node;
        if (mime?.StartsWith("multipart/", StringComparison.Ordinal) == true && node.TryGetProperty("parts", out var parts))
            foreach (var child in parts.EnumerateArray())
                foreach (var leaf in Parts(child, depth + 1)) yield return leaf;
    }
}
