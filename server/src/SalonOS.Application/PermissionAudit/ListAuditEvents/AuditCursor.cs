using System.Text;
using System.Text.Json;

namespace SalonOS.Application.PermissionAudit.ListAuditEvents;

public sealed record AuditCursor(DateTimeOffset OccurredAt, Guid Id)
{
    public string Encode()
    {
        var json = JsonSerializer.SerializeToUtf8Bytes(this);
        return Convert.ToBase64String(json).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    public static bool TryParse(string? value, out AuditCursor? cursor)
    {
        cursor = null;
        if (string.IsNullOrWhiteSpace(value))
            return true;
        try
        {
            var base64 = value.Replace('-', '+').Replace('_', '/');
            base64 = base64.PadRight(base64.Length + (4 - base64.Length % 4) % 4, '=');
            cursor = JsonSerializer.Deserialize<AuditCursor>(Convert.FromBase64String(base64));
            return cursor is not null && cursor.Id != Guid.Empty;
        }
        catch (Exception error) when (error is FormatException or JsonException)
        {
            return false;
        }
    }
}
