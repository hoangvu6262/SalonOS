using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace SalonOS.Domain.Gmail;

public sealed record BookingCandidate(MessageState Status, string? Reference = null, DateTime? LocalStart = null,
    int? DurationMinutes = null, string? Service = null, string? Employee = null, bool NoPreference = false,
    long? Quoted = null, long? Points = null, long? Expected = null,
    string? StoreId = null, string? SalonName = null, string? Address = null,
    RoutingResult? Routing = null, string? Provider = null, Guid? CustomerSourceId = null,
    DateTimeOffset? StartUtc = null, bool CanResolveDuration = false,
    Guid[]? ServiceIds = null, DateTimeOffset? ServiceEndUtc = null, DateTimeOffset? CleanupEndUtc = null);

public static partial class SalonBoardParser
{
    private const string Greeting = "HOT PEPPER Beauty「SALON BOARD」";

    public static bool HasBookingTemplate(string text)
    {
        var greeting = text.IndexOf(Greeting, StringComparison.Ordinal);
        var details = text.IndexOf("◇ご予約内容", StringComparison.Ordinal);
        return greeting >= 0 && details > greeting && text.IndexOf("■予約番号", StringComparison.Ordinal) > details &&
            text.IndexOf("■来店日時", StringComparison.Ordinal) > details;
    }

    [GeneratedRegex(@"^(\d{4})年(\d{1,2})月(\d{1,2})日(?:\s*\([月火水木金土日]\))?\s*(\d{1,2}):(\d{2})$")]
    private static partial Regex Visit();

    [GeneratedRegex(@"^(?:(\d{1,3})時間)?\s*(?:(\d{1,4})分)?$")]
    private static partial Regex Duration();

    [GeneratedRegex(@"\s*\d[\d,]*\s*⇒\s*\d[\d,]*円$", RegexOptions.NonBacktracking)]
    private static partial Regex CouponPrice();

    private static IEnumerable<(string Key, string Value)> Fields(string body)
    {
        string? section = null;
        string? previous = null;
        foreach (var line in body.Normalize(NormalizationForm.FormKC).Split('\n',
                     StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            if (previous?.EndsWith('様') == true && line.StartsWith(Greeting, StringComparison.Ordinal))
                yield return ("SalonName", previous[..^1].Trim());
            previous = line;
            if (line[0] is '■' or '◇' or '※')
            {
                section = line[0] == '■' ? line[1..].Trim() : null;
                continue;
            }
            if (section is "予約番号" or "来店日時" or "指名スタッフ" or "メニュー")
            {
                yield return (section, line);
                section = null;
                continue;
            }
            if (section == "ご利用クーポン")
            {
                if (line.StartsWith('[') && line.EndsWith(']')) continue;
                yield return ("クーポン", CouponPrice().Replace(line, "").Trim());
                section = null;
                continue;
            }
            if (section == "合計金額")
            {
                var parts = line.Split(' ', 2, StringSplitOptions.TrimEntries);
                if (parts.Length != 2) continue;
                switch (parts[0])
                {
                    case "予約時合計金額": yield return ("合計金額", parts[1]); break;
                    case "今回の利用ポイント": yield return ("利用ポイント", parts[1].Replace("ポイント", "")); break;
                    case "お支払い予定金額": yield return (parts[0], parts[1]); break;
                }
                continue;
            }
            var pair = line.Trim('(', ')').Split(':', 2, StringSplitOptions.TrimEntries);
            if (pair.Length == 2 && pair[0] is "予約番号" or "来店日時" or "指名スタッフ" or "メニュー" or
                "クーポン" or "所要時間目安" or "合計金額" or "利用ポイント" or "お支払い予定金額")
                yield return (pair[0], pair[1]);
        }
    }

    public static BookingCandidate Parse(string body)
    {
        var fields = new Dictionary<string, string>();
        foreach (var (key, value) in Fields(body))
        {
            if (value.Length > 0 && !fields.TryAdd(key, value) && fields[key] != value)
                return new(MessageState.NeedsReview);
        }
        string? Read(string key) => fields.GetValueOrDefault(key);
        long? Amount(string key) =>
            long.TryParse(Read(key)?.TrimStart('¥', '￥').TrimEnd('円', '点', 'P').Trim(),
                NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out var n) ? n : null;

        var reference = Read("予約番号");
        if (reference is null && !body.Contains("予約")) return new(MessageState.Ignored);
        var local = Visit().Replace(Read("来店日時") ?? "", "$1-$2-$3 $4:$5");
        DateTime? start = DateTime.TryParseExact(local, "yyyy-M-d H:mm", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var date) ? date : null;
        var duration = Duration().Match(Read("所要時間目安") ?? "");
        int.TryParse(duration.Groups[1].Value, out var hours);
        int.TryParse(duration.Groups[2].Value, out var minutes);
        var total = hours * 60 + minutes;
        var staff = Read("指名スタッフ");
        var service = Read("メニュー");
        if (Read("クーポン") is { } coupon) service = service is null ? coupon : $"{service} · {coupon}";
        var newBooking = reference != null && start.HasValue && service != null &&
            !body.Contains("予約変更") && !body.Replace("キャンセル料", "").Contains("キャンセル");
        return new(newBooking && total > 0 ? MessageState.Parsed : MessageState.NeedsReview, reference, start,
            total > 0 ? total : null, service, staff == "指名なし" ? null : staff, staff == "指名なし",
            Amount("合計金額"), Amount("利用ポイント"), Amount("お支払い予定金額"), SalonName: Read("SalonName"),
            CanResolveDuration: newBooking && Read("所要時間目安") == null);
    }
}
