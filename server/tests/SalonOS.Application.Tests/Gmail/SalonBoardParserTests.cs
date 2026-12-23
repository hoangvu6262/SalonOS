using SalonOS.Domain.Gmail;
using Xunit;
namespace SalonOS.Application.Tests.Gmail;

public class SalonBoardParserTests
{
    [Theory]
    [InlineData("1時間30分", 90)]
    [InlineData("150分", 150)]
    public void ExtractsLocalVisitAndExplicitNoPreference(string duration, int minutes)
    {
        var r = SalonBoardParser.Parse($"予約番号：TEST-01\n来店日時：2027年1月5日(火) 13:00\n所要時間目安：{duration}\nメニュー：ネイル\n指名スタッフ：指名なし\n合計金額：¥13,980\n利用ポイント：400\nお支払い予定金額：¥13,580");
        Assert.Equal("TEST-01", r.Reference);
        Assert.Equal(new DateTime(2027, 1, 5, 13, 0, 0), r.LocalStart);
        Assert.Equal(minutes, r.DurationMinutes);
        Assert.True(r.NoPreference);
        Assert.Equal("ネイル", r.Service);
        Assert.Equal(13980, r.Quoted);
        Assert.Equal(400, r.Points);
        Assert.Equal(13580, r.Expected);
        Assert.Equal(MessageState.Parsed, r.Status);
    }

    [Theory]
    [InlineData("広告", MessageState.Ignored)]
    [InlineData("予約番号：TEST-02", MessageState.NeedsReview)]
    [InlineData("予約番号：TEST-02\n来店日時：2027年2月30日 13:00", MessageState.NeedsReview)]
    public void HandlesIncompleteInput(string text, MessageState state) =>
        Assert.Equal(state, SalonBoardParser.Parse(text).Status);

    [Fact]
    public void ReadsRedactedMultilineBookingWithoutTreatingFeeNoticeAsCancellation()
    {
        const string body = """
            ---------- Thư đã chuyển tiếp ---------
            Tiêu đề: 【ポイント利用明日】予約連絡
            テスト店 様
            HOT PEPPER Beauty「SALON BOARD」にお客様から
            ポイントを利用したご予約が入りました。
            ◇ご予約内容
            ■予約番号
            　TEST-004
            ■氏名
            　テスト（テスト）
            ■来店日時
            　2027年1月5日（火）13:00
            ■指名スタッフ
            　指名なし
            ■メニュー
            　その他
            　（所要時間目安：1時間30分）
            ■ご利用クーポン
            　[全員]
            　【テスト】ネイル 15980⇒13980円
            　説明
            ■合計金額
            　予約時合計金額　13,980円
            　今回の利用ギフト券　利用なし
            　今回の利用ポイント　400ポイント
            　お支払い予定金額　13,580円
            ※キャンセル料等により異なる場合があります。
            ◇ご予約付加情報
            ■なりたいイメージ
            　なし
            """;
        var result = SalonBoardParser.Parse(body);
        Assert.Equal(new BookingCandidate(MessageState.Parsed, "TEST-004", new DateTime(2027, 1, 5, 13, 0, 0),
            90, "その他 · 【テスト】ネイル", null, true, 13980, 400, 13580, SalonName: "テスト店"), result);
        Assert.Equal(MessageState.NeedsReview, SalonBoardParser.Parse(body + "\n予約キャンセル").Status);
        Assert.Equal(MessageState.NeedsReview, SalonBoardParser.Parse(body + "\n■予約番号\nOTHER").Status);
    }

    [Fact]
    public void OnlyPausedConnectionsCanResume()
    {
        Assert.Equal(ConnectionState.Active, ConnectionState.Disabled.Transition(ConnectionAction.Enable));
        Assert.Null(ConnectionState.ReconnectRequired.Transition(ConnectionAction.Enable));
        Assert.Null(ConnectionState.Disconnected.Transition(ConnectionAction.Enable));
        Assert.Equal(ConnectionState.Disabled, ConnectionState.Active.Transition(ConnectionAction.Disable));
    }

    [Fact]
    public void OnlyANewBookingCanUseConfiguredDuration()
    {
        const string mail = "予約番号:REF1\n来店日時:2027年1月1日 10:00\n指名スタッフ:指名なし\nメニュー:Gel";
        Assert.True(SalonBoardParser.Parse(mail).CanResolveDuration);
        Assert.False(SalonBoardParser.Parse(mail + "\n予約変更").CanResolveDuration);
        Assert.False(SalonBoardParser.Parse(mail + "\nキャンセル").CanResolveDuration);
        Assert.False(SalonBoardParser.Parse(mail + "\n所要時間目安:bad").CanResolveDuration);
    }
}
