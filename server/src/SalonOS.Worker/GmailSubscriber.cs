using Google.Api.Gax;
using Google.Cloud.PubSub.V1;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SalonOS.Application.Gmail;

namespace SalonOS.Worker;

internal sealed class GmailSubscriber(IConfiguration config, IGoogleAuthorization google, SyncSettings settings,
    GmailDelivery delivery, ILogger<GmailSubscriber> logger) : BackgroundService
{
    private const int MaxConcurrentSignals = 8;
    private static readonly TimeSpan ShutdownTimeout = TimeSpan.FromSeconds(10);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var subscription = config["Gmail:PullSubscription"];
        if (string.IsNullOrWhiteSpace(subscription))
        {
            logger.LogInformation("Gmail StreamingPull is disabled. No subscription configured.");
            return;
        }
        if (!google.Configured || string.IsNullOrWhiteSpace(settings.Topic) ||
            !SubscriptionName.TryParse(subscription, out var name))
        {
            logger.LogError("Gmail StreamingPull requires OAuth, a topic and a full subscription name.");
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var subscriber = await new SubscriberClientBuilder
                {
                    SubscriptionName = name,
                    ClientCount = 1,
                    Settings = new SubscriberClient.Settings { FlowControlSettings = new FlowControlSettings(MaxConcurrentSignals, null) }
                }.BuildAsync(stoppingToken);
                var listening = subscriber.StartAsync(delivery.ReceiveAsync);
                logger.LogInformation("Gmail StreamingPull listener started.");
                try { await listening.WaitAsync(stoppingToken); }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    await subscriber.StopAsync(new SubscriberClient.ShutdownOptions { Timeout = ShutdownTimeout },
                        CancellationToken.None);
                    return;
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { return; }
            catch (Exception ex)
            {
                logger.LogWarning("Gmail StreamingPull interrupted ({ErrorType}). Check credentials and subscription access. Retrying.",
                    ex.GetType().Name);
            }
            await Task.Delay(SyncSettings.RetryDelay, stoppingToken);
        }
    }
}
