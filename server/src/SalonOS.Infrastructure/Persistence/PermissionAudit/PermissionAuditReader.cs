using Microsoft.EntityFrameworkCore;
using SalonOS.Application.Abstractions.PermissionAudit;
using SalonOS.Application.PermissionAudit.ListAuditEvents;

namespace SalonOS.Infrastructure.Persistence.PermissionAudit;

public sealed class PermissionAuditReader(SalonOSDbContext db) : IPermissionAuditReader
{
    public async Task<PermissionAuditPage> ReadAsync(
        Guid organizationId,
        DateTimeOffset? beforeOccurredAt,
        Guid? beforeId,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var query = db.PermissionAuditEvents.AsNoTracking()
            .Where(entry => entry.OrganizationId == organizationId);
        if (beforeOccurredAt is not null && beforeId is not null)
        {
            query = query.Where(entry => entry.OccurredAt < beforeOccurredAt ||
                entry.OccurredAt == beforeOccurredAt && entry.Id.CompareTo(beforeId.Value) < 0);
        }

        var rows = await query.OrderByDescending(entry => entry.OccurredAt)
            .ThenByDescending(entry => entry.Id)
            .Take(pageSize + 1)
            .ToListAsync(cancellationToken);
        var hasMore = rows.Count > pageSize;
        var page = rows.Take(pageSize).Select(entry => new PermissionAuditItem(
            entry.Id,
            entry.OccurredAt,
            entry.ActorAccountId,
            entry.ActorMemberId,
            entry.ActionCode,
            entry.TargetType,
            entry.TargetId,
            entry.BeforeState?.RootElement.GetRawText(),
            entry.AfterState?.RootElement.GetRawText(),
            entry.CorrelationId)).ToArray();
        var last = page.LastOrDefault();
        var nextCursor = hasMore && last is not null
            ? new AuditCursor(last.OccurredAt, last.Id).Encode()
            : null;
        return new(page, nextCursor);
    }
}
