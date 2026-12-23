using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SalonOS.Application.Gmail;
using SalonOS.Application.Gmail.ProcessInbox;
using SalonOS.Application.Availability.CheckVisit;
using SalonOS.Application.Notifications;
using SalonOS.Domain.Authorization;
using SalonOS.Domain.Gmail;
using SalonOS.Infrastructure.Gmail;
using SalonOS.Infrastructure.Persistence.Entities.Gmail;

namespace SalonOS.Infrastructure.Persistence.Gmail;

public sealed class SyncQueue(SalonOSDbContext db, GmailProtection keys, SyncSettings settings, TimeProvider clock,
    INotificationStore notifications, VisitQuery visits) : ISyncQueue
{
    private readonly BookingRoutingQuery routing = new(db, visits);
    private const int MaxPower = 6;
    private IQueryable<GmailConnection> Enabled => db.GmailConnections.Where(x =>
        x.Status == ConnectionState.Active && db.OrganizationFeatures.Any(f => f.OrganizationId == x.OrganizationId &&
            f.FeatureCode == FeatureCodes.Gmail && f.IsEnabled));

    public async Task<SyncJob?> ClaimAsync(CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        await db.GmailConnections.Where(x => x.Status == ConnectionState.Authorizing && x.ExpiresAt < now).ExecuteDeleteAsync(ct);
        await db.GmailRuns.Where(r => (r.Status == RunState.Queued || r.Status == RunState.Running)
            && !Enabled.Any(c => c.OrganizationId == r.OrganizationId && c.Id == r.ConnectionId))
            .ExecuteUpdateAsync(u => u.SetProperty(x => x.Status, RunState.Stopped).SetProperty(x => x.FinishedAt, now), ct);

        await db.Database.ExecuteSqlInterpolatedAsync($"""
            WITH queued AS (
                INSERT INTO gmail_sync_runs (organization_id,connection_id,id)
                SELECT c.organization_id,c.id,gen_random_uuid() FROM gmail_connections c JOIN organization_features f
                  ON f.organization_id=c.organization_id AND f.feature_code={FeatureCodes.Gmail} AND f.is_enabled
                WHERE c.status='Active' AND c.next_poll <= {now}
                ON CONFLICT DO NOTHING
                RETURNING organization_id, connection_id
            )
            SELECT pg_notify({GmailConnectionChanges.Channel}, c.organization_id::text || '/' || coalesce(c.branch_id::text,''))
            FROM queued q JOIN gmail_connections c ON c.organization_id=q.organization_id AND c.id=q.connection_id
            """, ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var rows = await db.GmailRuns.FromSqlInterpolated($"""
            SELECT * FROM gmail_sync_runs WHERE status='Queued' OR (status='Running' AND lease_until <= {now})
            ORDER BY queued_at LIMIT 1 FOR UPDATE SKIP LOCKED
            """).ToListAsync(ct);
        var run = rows.SingleOrDefault();
        if (run == null) return null;
        var inbox = await Enabled.AsNoTracking().SingleOrDefaultAsync(x => x.OrganizationId == run.OrganizationId &&
            x.Id == run.ConnectionId, ct);
        if (inbox == null) return null;
        var credentials = await db.GmailCredentials.AsNoTracking().SingleOrDefaultAsync(x =>
            x.OrganizationId == inbox.OrganizationId && x.ConnectionId == inbox.Id, ct);
        var zone = await db.Branches.Where(x => x.OrganizationId == inbox.OrganizationId && x.Id == inbox.BranchId)
            .Select(x => x.TimeZone).SingleOrDefaultAsync(ct);
        var token = credentials == null || credentials.TokenExpiresAt <= now ? null :
            keys.Open(inbox.OrganizationId, inbox.Id, credentials.ProtectedToken);
        var source = await routing.SourceAsync(inbox.OrganizationId, inbox.Id, ct);
        run.Status = RunState.Running;
        run.Lease = Guid.NewGuid();
        run.LeaseUntil = now + SyncSettings.LeaseDuration;
        run.StartedAt ??= now;
        await db.SaveChangesAsync(ct);
        await GmailConnectionChanges.PublishAsync(db, new(inbox.OrganizationId, inbox.BranchId), ct);
        await tx.CommitAsync(ct);
        db.ChangeTracker.Clear();
        return new(inbox.OrganizationId, inbox.Id, run.Id, run.Lease.Value, inbox.Version, token,
            inbox.StartDate, zone, inbox.Checkpoint, inbox.WatchExpiresAt) { SalonBoardSourceId = source };
    }

    private IQueryable<GmailRun> Owned(SyncJob j) => db.GmailRuns.Where(r =>
        r.OrganizationId == j.Org && r.ConnectionId == j.Inbox && r.Id == j.Run && r.Lease == j.Lease &&
        r.Status == RunState.Running && r.LeaseUntil > clock.GetUtcNow() &&
        Enabled.Any(c => c.OrganizationId == j.Org && c.Id == j.Inbox && c.Version == j.Version));

    public async Task<bool> PendingAsync(SyncJob j, string id, CancellationToken ct)
    {
        var until = clock.GetUtcNow() + SyncSettings.LeaseDuration;
        if (await Owned(j).ExecuteUpdateAsync(u => u.SetProperty(r => r.LeaseUntil, until), ct) != 1)
            throw new LeaseLostException();
        if (j.SalonBoardSourceId == null || await routing.SourceAsync(j.Org, j.Inbox, ct) != j.SalonBoardSourceId)
            throw new LeaseLostException();
        return !await db.GmailMessages.AnyAsync(m => m.OrganizationId == j.Org && m.ConnectionId == j.Inbox &&
            m.MessageId == id && m.Status != MessageState.Pending && m.Status != MessageState.Failed, ct);
    }

    public async Task RecordAsync(SyncJob j, string id, BookingCandidate result, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        if (await Enabled.Where(x => x.OrganizationId == j.Org && x.Id == j.Inbox && x.Version == j.Version)
            .ExecuteUpdateAsync(u => u.SetProperty(x => x.NextPoll, x => x.NextPoll), ct) != 1) throw new LeaseLostException();
        if (!await routing.EligibleAsync(j, ct)) throw new LeaseLostException();
        var branch = await Enabled.Where(c => c.OrganizationId == j.Org && c.Id == j.Inbox)
            .Select(c => c.BranchId).SingleAsync(ct);
        if (result.Status is MessageState.Parsed or MessageState.NeedsReview)
            result = await routing.ResolveAsync(j, branch, result with
                { Provider = SalonBoardMailPolicy.Code, CustomerSourceId = j.SalonBoardSourceId }, ct);

        // A new message with the same reference may be an update. Preserve it for review.
        if (result.Status == MessageState.Parsed && result.Reference != null)
        {
            var reference = JsonSerializer.Serialize(new { result.Reference });
            if (await db.GmailMessages.AnyAsync(m => m.OrganizationId == j.Org && m.ConnectionId == j.Inbox &&
                m.Status == MessageState.Parsed && EF.Functions.JsonContains(m.Result!, reference), ct))
                result = result with { Status = MessageState.NeedsReview, Routing = new(null, null, "duplicate_reference") };
        }
        var updated = await Owned(j).ExecuteUpdateAsync(u => u
            .SetProperty(r => r.LeaseUntil, now + SyncSettings.LeaseDuration)
            .SetProperty(r => r.Scanned, r => r.Scanned + 1)
            .SetProperty(r => r.Parsed, r => r.Parsed + (result.Status == MessageState.Parsed ? 1 : 0))
            .SetProperty(r => r.Review, r => r.Review + (result.Status == MessageState.NeedsReview ? 1 : 0))
            .SetProperty(r => r.Ignored, r => r.Ignored + (result.Status == MessageState.Ignored ? 1 : 0)), ct);
        if (updated == 0) throw new LeaseLostException();
        db.GmailMessages.Add(new GmailMessage
        {
            OrganizationId = j.Org, ConnectionId = j.Inbox, MessageId = id, Status = result.Status,
            ProcessedAt = now, Attempts = 1,
            Result = result.Status == MessageState.Ignored ? null : JsonSerializer.Serialize(result)
        });
        if (result.Status is MessageState.Parsed or MessageState.NeedsReview)
        {
            await notifications.PublishCandidateAsync(j.Org, branch, j.Inbox, id,
                result.Status == MessageState.Parsed ? NotificationEvents.BookingCandidate :
                    NotificationEvents.BookingReview, ct);
        }
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        db.ChangeTracker.Clear();
    }

    public async Task FinishAsync(SyncJob j, string? checkpoint, GoogleFailure? error, CancellationToken ct)
    {
        // Discard any tracked writes left by a rolled-back candidate transaction.
        db.ChangeTracker.Clear();
        var now = clock.GetUtcNow();
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        if (await Enabled.Where(x => x.OrganizationId == j.Org && x.Id == j.Inbox && x.Version == j.Version)
            .ExecuteUpdateAsync(u => u.SetProperty(x => x.NextPoll, x => x.NextPoll), ct) != 1) return;
        var inbox = await Enabled.SingleOrDefaultAsync(x => x.OrganizationId == j.Org && x.Id == j.Inbox &&
            x.Version == j.Version, ct);
        if (inbox == null) return;
        var run = await Owned(j).SingleOrDefaultAsync(ct);
        if (run == null) return;
        run.FinishedAt = now;
        var paused = error == null && (j.ImportPaused || !await routing.EligibleAsync(j, ct));
        run.Status = paused ? RunState.Stopped : error == null ? RunState.Completed : RunState.Failed;
        run.Failure = inbox.Failure = error?.Message;
        if (error == null)
        {
            if (!paused)
            {
                inbox.Checkpoint = checkpoint;
                inbox.LastSuccess = now;
            }
            inbox.Attempts = 0;
        }
        else
        {
            run.Failed++;
            inbox.Attempts++;
            if (error.Message == GoogleFailure.Revoked)
            {
                inbox.Status = ConnectionState.ReconnectRequired;
                inbox.Version++;
            }
        }
        if (j.RenewedWatchExpiresAt is { } expires) inbox.WatchExpiresAt = expires;
        var delay = error == null ? TimeSpan.FromSeconds(settings.ReconcileSeconds) :
            SyncSettings.RetryDelay * Math.Pow(2, Math.Min(MaxPower, inbox.Attempts - 1));
        inbox.NextPoll = now + (error?.RetryAfter is { } wait && wait > delay ? wait : delay);
        if (error == null && settings.Topic is { Length: > 0 } && inbox.WatchExpiresAt is { } watchExpiry)
        {
            var renewAt = watchExpiry.AddDays(-6);
            if (renewAt < inbox.NextPoll) inbox.NextPoll = renewAt > now ? renewAt : now + SyncSettings.RetryDelay;
        }
        if (!paused && error == null && decimal.TryParse(checkpoint, out var completed) && inbox.PushHistoryId is { } hint)
        {
            if (hint > completed) inbox.NextPoll = now;
            else inbox.PushHistoryId = null;
        }
        // Lock the live claim before committing a checkpoint, even on empty pages.
        if (await Owned(j).ExecuteUpdateAsync(u => u.SetProperty(r => r.LeaseUntil, r => r.LeaseUntil), ct) != 1) return;
        await db.SaveChangesAsync(ct);
        await GmailConnectionChanges.PublishAsync(db, new(inbox.OrganizationId, inbox.BranchId), ct);
        await tx.CommitAsync(ct);
    }
}
