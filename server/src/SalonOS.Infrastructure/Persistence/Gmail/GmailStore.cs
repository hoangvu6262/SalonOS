using Microsoft.EntityFrameworkCore;
using Npgsql;
using SalonOS.Application.Gmail;
using SalonOS.Domain.Gmail;
using SalonOS.Infrastructure.Gmail;
using SalonOS.Infrastructure.Persistence.Entities.Gmail;

namespace SalonOS.Infrastructure.Persistence.Gmail;

public sealed class GmailStore(SalonOSDbContext db, GmailProtection protection, TimeProvider clock) : IGmailStore
{
    private IQueryable<GmailConnection> Scoped(InboxScope s) => db.GmailConnections
        .Where(x => x.OrganizationId == s.OrganizationId && x.BranchId == s.BranchId);

    private IQueryable<GmailRun> Runs(Guid org, Guid id) =>
        db.GmailRuns.Where(r => r.OrganizationId == org && r.ConnectionId == id);

    internal static IQueryable<GmailConnection> Mailboxes(SalonOSDbContext db, InboxScope scope) =>
        db.GmailConnections.AsNoTracking().Where(x => x.OrganizationId == scope.OrganizationId &&
            x.Status != ConnectionState.Authorizing && (scope.BranchId == null || x.BranchId == scope.BranchId));

    public async Task<IReadOnlyList<Inbox>> ListAsync(InboxScope scope, CancellationToken ct)
    {
        return await Mailboxes(db, scope).OrderBy(x => x.Email).Select(x => new Inbox(x.Id, x.BranchId, x.Email!, x.Status.ToString(),
            x.StartDate, x.Version, x.LastSuccess, x.Failure, db.GmailRuns.Any(r => r.OrganizationId == x.OrganizationId &&
            r.ConnectionId == x.Id && (r.Status == RunState.Queued || r.Status == RunState.Running)))).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<RunSummary>?> HistoryAsync(InboxScope scope, Guid id, CancellationToken ct)
    {
        if (!await Scoped(scope).AnyAsync(x => x.Id == id && x.Status != ConnectionState.Authorizing, ct)) return null;
        return await Runs(scope.OrganizationId, id).OrderByDescending(r => r.QueuedAt)
            .Select(r => new RunSummary(r.Id, r.Manual, r.Status.ToString(), r.QueuedAt, r.FinishedAt,
                r.Scanned, r.Parsed, r.Ignored, r.Review, r.Failed, r.Failure)).ToListAsync(ct);
    }

    public async Task<bool> BeginAsync(Challenge request, DateOnly? start, CancellationToken ct)
    {
        if (start is null)
            return await Scoped(request.Scope).Where(x => x.Id == request.Id && x.Version == request.Version &&
                x.Status != ConnectionState.Authorizing).ExecuteUpdateAsync(u => u
                    .SetProperty(x => x.Nonce, request.Nonce).SetProperty(x => x.ExpiresAt, request.ExpiresAt), ct) == 1;
        db.GmailConnections.Add(new GmailConnection { Id = request.Id, OrganizationId = request.Scope.OrganizationId,
            BranchId = request.Scope.BranchId, StartDate = start.Value, Status = ConnectionState.Authorizing,
            Nonce = request.Nonce, ExpiresAt = request.ExpiresAt, NextPoll = clock.GetUtcNow() });
        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> ConsumeAsync(Challenge request, CancellationToken ct) =>
        await Scoped(request.Scope).Where(x => x.Id == request.Id && x.Version == request.Version &&
            x.Nonce == request.Nonce && x.ExpiresAt > clock.GetUtcNow())
            .ExecuteUpdateAsync(u => u.SetProperty(x => x.Nonce, (Guid?)null), ct) == 1;

    private Task<GmailCredential?> Credential(Guid org, Guid id, CancellationToken ct) =>
        db.GmailCredentials.SingleOrDefaultAsync(x => x.OrganizationId == org && x.ConnectionId == id, ct);

    public async Task<bool> ConnectAsync(Challenge request, Grant grant, CancellationToken ct)
    {
        var row = await Scoped(request.Scope).SingleOrDefaultAsync(x => x.Id == request.Id &&
            x.Version == request.Version && x.Nonce == null && x.ExpiresAt > clock.GetUtcNow(), ct);
        if (row == null || (row.Email != null && !row.Email.Equals(grant.Email, StringComparison.OrdinalIgnoreCase))) return false;
        var token = await Credential(row.OrganizationId, row.Id, ct);
        if (token == null)
        {
            token = new GmailCredential { OrganizationId = row.OrganizationId, ConnectionId = row.Id };
            db.GmailCredentials.Add(token);
        }
        token.ProtectedToken = protection.Seal(row.OrganizationId, row.Id, grant.RefreshToken);
        token.TokenExpiresAt = grant.ExpiresAt;
        row.Email = grant.Email;
        row.Status = ConnectionState.Active;
        row.ExpiresAt = null;
        row.NextPoll = clock.GetUtcNow();
        row.WatchExpiresAt = null;
        row.Failure = null;
        row.Attempts = 0;
        row.Version++;
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        try
        {
            await db.SaveChangesAsync(ct);
            await StopRuns(row, ct);
            await GmailConnectionChanges.PublishAsync(db, request.Scope, ct);
            await tx.CommitAsync(ct);
            return true;
        }
        catch (DbUpdateConcurrencyException) { return false; }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        { return false; }
    }

    private Task<int> StopRuns(GmailConnection row, CancellationToken ct) =>
        StopRunsAsync(db, row.OrganizationId, row.Id, clock.GetUtcNow(), ct);

    internal static Task<int> StopRunsAsync(SalonOSDbContext db, Guid org, Guid id, DateTimeOffset now, CancellationToken ct) =>
        db.GmailRuns.Where(r => r.OrganizationId == org && r.ConnectionId == id &&
            (r.Status == RunState.Queued || r.Status == RunState.Running))
            .ExecuteUpdateAsync(u => u.SetProperty(r => r.Status, RunState.Stopped)
                .SetProperty(r => r.FinishedAt, now), ct);

    public async Task<TransitionResult> ChangeAsync(InboxScope scope, Guid id, long version, ConnectionAction action, CancellationToken ct)
    {
        var row = await Scoped(scope).SingleOrDefaultAsync(x => x.Id == id && x.Version == version, ct);
        if (row == null || row.Status.Transition(action) is not { } next) return new(false);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        string? secret = null;
        if (next == ConnectionState.Disconnected && await Credential(row.OrganizationId, id, ct) is { } token)
        {
            secret = protection.Open(row.OrganizationId, id, token.ProtectedToken);
            db.GmailCredentials.Remove(token);
        }
        row.Status = next;
        row.Nonce = null;
        row.ExpiresAt = null;
        row.Version++;
        row.NextPoll = clock.GetUtcNow();
        row.WatchExpiresAt = null;
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { return new(false); }
        await StopRuns(row, ct);
        await GmailConnectionChanges.PublishAsync(db, scope, ct);
        await tx.CommitAsync(ct);
        return new(true, secret);
    }

    public async Task<Guid?> QueueAsync(InboxScope scope, Guid id, long version, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var locked = await Scoped(scope).Where(x => x.Id == id && x.Version == version && x.Status == ConnectionState.Active)
            .ExecuteUpdateAsync(u => u.SetProperty(x => x.NextPoll, x => x.NextPoll), ct);
        if (locked != 1) return null;
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO gmail_sync_runs(organization_id,connection_id,id,manual)
            VALUES ({scope.OrganizationId},{id},{Guid.NewGuid()},true) ON CONFLICT DO NOTHING
            """, ct);
        var run = await Runs(scope.OrganizationId, id).Where(r => r.Status == RunState.Queued || r.Status == RunState.Running)
            .Select(r => (Guid?)r.Id).SingleOrDefaultAsync(ct);
        await GmailConnectionChanges.PublishAsync(db, scope, ct);
        await tx.CommitAsync(ct);
        return run;
    }
}
