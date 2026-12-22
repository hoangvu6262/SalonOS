using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SalonOS.Application.Gmail;
using SalonOS.Application.Gmail.ProcessInbox;

namespace SalonOS.Worker;

public sealed class GmailWorker(IServiceScopeFactory scopes, ILogger<GmailWorker> logger, IGoogleAuthorization google)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!google.Configured)
        {
            logger.LogWarning("Gmail processing is disabled until OAuth is configured.");
            return;
        }
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var handler = scope.ServiceProvider.GetRequiredService<ProcessInboxHandler>();
                if (await handler.HandleAsync(stoppingToken)) continue;
            }
            catch (Exception) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("Gmail processing interrupted. Retrying on the next queue check.");
            }
            await Task.Delay(SyncSettings.QueueCheck, stoppingToken);
        }
    }
}
