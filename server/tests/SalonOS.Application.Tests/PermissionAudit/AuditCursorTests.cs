using SalonOS.Application.PermissionAudit.ListAuditEvents;
using Xunit;

namespace SalonOS.Application.Tests.PermissionAudit;

public sealed class AuditCursorTests
{
    [Fact]
    public void CursorRoundTripsAndRejectsInvalidInput()
    {
        var expected = new AuditCursor(DateTimeOffset.Parse("2026-12-16T10:11:12Z"), Guid.NewGuid());

        Assert.True(AuditCursor.TryParse(expected.Encode(), out var actual));
        Assert.Equal(expected, actual);
        Assert.False(AuditCursor.TryParse("not-base64", out _));
    }
}
