using System.Text.Json;
using System.Text.Json.Serialization;
using Google.Cloud.PubSub.V1;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SalonOS.Application.Gmail;

namespace SalonOS.Worker;

public sealed class GmailDelivery(IServiceScopeFactory scopes, ILogger<GmailDelivery> logger)
{
    private const int MaxHintBytes = 16 * 1024;
    private const int MaxEmailLength = 320;

    private sealed record Hint(
        [property: JsonPropertyName("emailAddress")] string? Email,
        [property: JsonPropertyName("historyId"), JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] ulong HistoryId);

    public async Task<SubscriberClient.Reply> ReceiveAsync(PubsubMessage message, CancellationToken ct)
    {
        Hint? hint = null;
        try
        {
            // The SDK has already decoded the Pub/Sub data bytes.
            if (message.Data.Length <= MaxHintBytes)
                hint = JsonSerializer.Deserialize<Hint>(message.Data.Span);
        }
        catch (JsonException) { }

        if (hint == null || hint.HistoryId == 0 || string.IsNullOrWhiteSpace(hint.Email) || hint.Email.Length > MaxEmailLength)
        {
            logger.LogWarning("Discarding malformed Gmail notification.");
            return SubscriberClient.Reply.Ack;
        }

        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var queue = scope.ServiceProvider.GetRequiredService<IGmailHistoryQueue>();
            await queue.SignalAsync(hint.Email, hint.HistoryId, ct);
            return SubscriberClient.Reply.Ack;
        }
        catch (Exception)
        {
            if (!ct.IsCancellationRequested)
                logger.LogWarning("Gmail notification could not be saved. Requesting redelivery.");
            return SubscriberClient.Reply.Nack;
        }
    }
}
