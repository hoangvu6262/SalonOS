using Npgsql;
using SalonOS.Application.Gmail;
using SalonOS.Application.Notifications;
using SalonOS.Infrastructure.Persistence.Gmail;

namespace SalonOS.Infrastructure.Persistence.Notifications;

public sealed class PostgresNotificationChangeFeed(string connectionString) : INotificationChangeFeed
{
    private const string Channel = "notification_recipient_changed";

    public async Task ListenAsync(Func<Guid, Task> changed, Func<InboxScope, Task> gmailChanged,
        Func<Task> reconnected, CancellationToken ct)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        var pending = new HashSet<Guid>();
        var pendingGmail = new HashSet<InboxScope>();
        connection.Notification += (_, e) =>
        {
            if (e.Channel == Channel && Guid.TryParse(e.Payload, out var account)) pending.Add(account);
            if (e.Channel == GmailConnectionChanges.Channel)
            {
                var parts = e.Payload.Split('/');
                if (parts.Length == 2 && Guid.TryParse(parts[0], out var org))
                {
                    if (parts[1].Length == 0) pendingGmail.Add(new(org, null));
                    else if (Guid.TryParse(parts[1], out var branch)) pendingGmail.Add(new(org, branch));
                }
            }
        };
        await connection.OpenAsync(ct);
        await using var command = new NpgsqlCommand("LISTEN " + Channel + "; LISTEN " + GmailConnectionChanges.Channel, connection);
        await command.ExecuteNonQueryAsync(ct);
        await reconnected();
        while (!ct.IsCancellationRequested)
        {
            await connection.WaitAsync(ct);
            foreach (var account in pending) await changed(account);
            foreach (var scope in pendingGmail) await gmailChanged(scope);
            pending.Clear();
            pendingGmail.Clear();
        }
    }
}
