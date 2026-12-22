using Microsoft.EntityFrameworkCore;
using SalonOS.Application.Gmail.ReceivePush;
using SalonOS.Domain.Authorization;

namespace SalonOS.Infrastructure.Persistence.Gmail;

public sealed class GmailPushQueue(SalonOSDbContext db, TimeProvider clock) : IGmailPushQueue
{
    public async Task SignalAsync(string email, decimal historyId, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        // The durable history hint also covers arrivals during a claimed run.
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE gmail_connections c
            SET push_history_id = {historyId},
                next_poll = CASE WHEN c.attempts > 0 THEN c.next_poll ELSE LEAST(c.next_poll, {now}) END
            WHERE lower(c.email) = lower({email}) AND c.status = 'Active'
              AND (c.push_history_id IS NULL OR c.push_history_id < {historyId})
              AND (CASE WHEN length(c.checkpoint) <= 20 AND c.checkpoint ~ '^[0-9]+$' THEN c.checkpoint::numeric ELSE 0 END) < {historyId}
              AND EXISTS (SELECT 1 FROM organization_features f WHERE f.organization_id = c.organization_id
                  AND f.feature_code = {FeatureCodes.Gmail} AND f.is_enabled)
            """, ct);
    }
}
