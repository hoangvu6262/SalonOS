using Microsoft.AspNetCore.SignalR;
using SalonOS.Application.Notifications;
using SalonOS.Application.Gmail;

namespace SalonOS.Api.Notifications;

public sealed class NotificationRelay(INotificationChangeFeed feed, IHubContext<NotificationHub> hub,
    ILogger<NotificationRelay> logger) : BackgroundService
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(5);

    private Task PublishGmailAsync(InboxScope scope, CancellationToken ct)
    {
        var groups = new[] { NotificationHub.GmailGroup(scope), NotificationHub.GmailGroup(new(scope.OrganizationId, null)) };
        return hub.Clients.Groups(groups.Distinct().ToArray()).SendAsync(NotificationHub.GmailChanged, ct);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // Refresh hints contain no notification data. HTTP list/read always re-evaluate access.
                await feed.ListenAsync(
                    account => hub.Clients.User(account.ToString()).SendAsync(NotificationHub.Changed, stoppingToken),
                    scope => PublishGmailAsync(scope, stoppingToken),
                    async () =>
                    {
                        await hub.Clients.All.SendAsync(NotificationHub.Changed, stoppingToken);
                        await hub.Clients.All.SendAsync(NotificationHub.GmailChanged, stoppingToken);
                    }, stoppingToken);
            }
            catch (Exception) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("Notification relay interrupted. Reconnecting.");
                await Task.Delay(RetryDelay, stoppingToken);
            }
        }
    }
}
