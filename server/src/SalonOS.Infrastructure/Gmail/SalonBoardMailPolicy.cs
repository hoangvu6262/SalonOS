namespace SalonOS.Infrastructure.Gmail;

public interface ISalonBoardEvidence
{
    bool AcceptsOriginal(System.Text.Json.JsonElement metadata);
}

public static class SalonBoardMailPolicy
{
    public const string Name = "SALON BOARD";
    public const string Code = "salon_board";
    public const string Sender = "yoyaku_system@salonboard.com";
    public static bool MatchesSender(string? from) =>
        System.Net.Mail.MailAddress.TryCreate(from, out var address) &&
        string.Equals(address.Address, Sender, StringComparison.OrdinalIgnoreCase);
    public static bool MatchesSubject(string subject) =>
        subject.Trim() == "【ポイント利用明日】予約連絡";
}
