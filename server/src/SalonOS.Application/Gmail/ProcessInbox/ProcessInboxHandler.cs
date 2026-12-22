using SalonOS.Domain.Gmail;

namespace SalonOS.Application.Gmail.ProcessInbox;

public sealed record SyncJob(Guid Org, Guid Inbox, Guid Run, Guid Lease, long Version, string? Token,
    DateOnly Since, string? Zone, string? Checkpoint, DateTimeOffset? WatchExpiresAt = null)
{
    public bool ImportPaused { get; set; }
    public Guid? SalonBoardSourceId { get; init; }
    public DateTimeOffset? RenewedWatchExpiresAt { get; set; }
}

public interface IMailReader
{
    Task<string?> ReadAsync(SyncJob job, Func<string, Task<bool>> pending,
        Func<string, BookingCandidate, Task> record, CancellationToken ct);
}

public interface ISyncQueue
{
    Task<SyncJob?> ClaimAsync(CancellationToken ct);
    Task<bool> PendingAsync(SyncJob job, string id, CancellationToken ct);
    Task RecordAsync(SyncJob job, string id, BookingCandidate result, CancellationToken ct);
    Task FinishAsync(SyncJob job, string? checkpoint, GoogleFailure? error, CancellationToken ct);
}

public sealed class LeaseLostException : Exception;

public sealed class ProcessInboxHandler(ISyncQueue queue, IMailReader reader)
{
    public async Task<bool> HandleAsync(CancellationToken ct)
    {
        var job = await queue.ClaimAsync(ct);
        if (job == null) return false;
        try
        {
            if (job.Token == null) throw new GoogleFailure(GoogleFailure.Revoked);
            var checkpoint = await reader.ReadAsync(job, id => queue.PendingAsync(job, id, ct),
                (id, result) => queue.RecordAsync(job, id, result, ct), ct);
            await queue.FinishAsync(job, checkpoint, null, ct);
        }
        catch (LeaseLostException)
        {
            // Catalog deactivation can invalidate the source while this lease is still current.
            job.ImportPaused = true;
            await queue.FinishAsync(job, null, null, ct);
        }
        catch (GoogleFailure failure) { await queue.FinishAsync(job, null, failure, ct); }
        catch (Exception) when (!ct.IsCancellationRequested)
        {
            await queue.FinishAsync(job, null, new GoogleFailure(GoogleFailure.Temporary), ct);
        }
        return true;
    }
}
