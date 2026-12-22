namespace SalonOS.Application.Gmail.ReceivePush;

public interface IGmailPushQueue
{
    Task SignalAsync(string email, decimal historyId, CancellationToken ct);
}

public sealed class ReceivePushHandler(IGmailPushQueue queue)
{
    public Task HandleAsync(string email, decimal historyId, CancellationToken ct) =>
        queue.SignalAsync(email, historyId, ct);
}
