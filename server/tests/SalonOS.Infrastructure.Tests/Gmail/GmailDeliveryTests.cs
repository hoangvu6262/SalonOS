using Google.Cloud.PubSub.V1;
using Google.Protobuf;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using SalonOS.Application.Gmail;
using SalonOS.Worker;
using Xunit;

namespace SalonOS.Infrastructure.Tests.Gmail;

public sealed class GmailDeliveryTests
{
    private sealed class Queue : IGmailHistoryQueue
    {
        public readonly TaskCompletionSource Saved = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public (string, decimal)? Received;

        public Task SignalAsync(string email, decimal historyId, CancellationToken ct)
        {
            Received = (email, historyId);
            return Saved.Task.WaitAsync(ct);
        }
    }

    private static PubsubMessage Message(string json) => new() { Data = ByteString.CopyFromUtf8(json) };

    [Theory]
    [InlineData("123")]
    [InlineData("\"123\"")]
    public async Task AckWaitsForDurableSignal(string history)
    {
        var queue = new Queue();
        await using var services = new ServiceCollection().AddSingleton<IGmailHistoryQueue>(queue).BuildServiceProvider();
        var delivery = new GmailDelivery(services.GetRequiredService<IServiceScopeFactory>(), NullLogger<GmailDelivery>.Instance);
        var reply = delivery.ReceiveAsync(Message($$"""{"emailAddress":"test@example.org","historyId":{{history}}}"""), default);
        Assert.False(reply.IsCompleted);
        Assert.Equal(("test@example.org", 123m), queue.Received);
        queue.Saved.SetResult();
        Assert.Equal(SubscriberClient.Reply.Ack, await reply);
    }

    [Fact]
    public async Task DatabaseFailureRequestsRedelivery()
    {
        var queue = new Queue();
        queue.Saved.SetException(new TimeoutException());
        await using var services = new ServiceCollection().AddSingleton<IGmailHistoryQueue>(queue).BuildServiceProvider();
        var delivery = new GmailDelivery(services.GetRequiredService<IServiceScopeFactory>(), NullLogger<GmailDelivery>.Instance);
        var reply = await delivery.ReceiveAsync(Message("""{"emailAddress":"test@example.org","historyId":2}"""), default);
        Assert.Equal(SubscriberClient.Reply.Nack, reply);
    }

    [Theory]
    [InlineData("bad")]
    [InlineData("{}")]
    [InlineData("""{"emailAddress":"test@example.org","historyId":0}""")]
    [InlineData("""{"emailAddress":"test@example.org","historyId":-1}""")]
    [InlineData("""{"emailAddress":null,"historyId":"1"}""")]
    public async Task MalformedMessagesAreNotRetried(string json)
    {
        await using var services = new ServiceCollection().BuildServiceProvider();
        var delivery = new GmailDelivery(services.GetRequiredService<IServiceScopeFactory>(), NullLogger<GmailDelivery>.Instance);
        Assert.Equal(SubscriberClient.Reply.Ack, await delivery.ReceiveAsync(Message(json), default));
    }
}
