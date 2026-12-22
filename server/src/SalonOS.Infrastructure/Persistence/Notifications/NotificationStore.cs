using Microsoft.EntityFrameworkCore;
using SalonOS.Application.Notifications;
using SalonOS.Infrastructure.Persistence.Entities.Notifications;

namespace SalonOS.Infrastructure.Persistence.Notifications;

public sealed class NotificationStore(SalonOSDbContext db, NotificationAccess access, TimeProvider clock) : INotificationStore
{
    private const int PageSize = 50;

    private IQueryable<NotificationEntity> Visible(Guid organization, Guid? branch, bool includeShared) =>
        db.Notifications.Where(n => n.OrganizationId == organization &&
            (n.BranchId == branch || (includeShared && n.BranchId == null)));

    private IQueryable<NotificationRecipientEntity> Recipients(Guid account, Guid organization, Guid? branch, bool includeShared) =>
        db.NotificationRecipients.Where(r => r.OrganizationId == organization && r.AccountId == account &&
            Visible(organization, branch, includeShared).Any(n => n.Id == r.NotificationId));

    public async Task<NotificationPage> ListAsync(Guid account, Guid organization, Guid? branch, bool includeShared, CancellationToken ct)
    {
        var recipients = Recipients(account, organization, branch, includeShared);
        var unread = await recipients.CountAsync(r => r.ReadAt == null, ct);
        var items = await (from r in recipients
            join n in db.Notifications on new { r.OrganizationId, Id = r.NotificationId } equals new { n.OrganizationId, n.Id }
            orderby n.CreatedAt descending, n.Id descending
            select new NotificationItem(n.Id, n.EventType, n.CreatedAt, r.ReadAt)).Take(PageSize).ToListAsync(ct);
        return new(unread, items);
    }

    public async Task<bool> ReadAsync(Guid account, Guid organization, Guid? branch, bool includeShared, Guid? id, CancellationToken ct)
    {
        var rows = Recipients(account, organization, branch, includeShared).Where(r => id == null || r.NotificationId == id);
        if (id != null && !await rows.AnyAsync(ct)) return false;
        await rows.Where(r => r.ReadAt == null).ExecuteUpdateAsync(u => u.SetProperty(r => r.ReadAt, clock.GetUtcNow()), ct);
        return true;
    }

    public async Task PublishCandidateAsync(Guid organization, Guid? branch, Guid connection, string message, string eventType, CancellationToken ct)
    {
        var accounts = await db.OrganizationMembers.Where(m => m.OrganizationId == organization && m.IsActive)
            .Select(m => m.AccountId).ToListAsync(ct);
        var id = Guid.NewGuid();
        db.Notifications.Add(new NotificationEntity
        {
            OrganizationId = organization, Id = id, BranchId = branch, EventType = eventType,
            ConnectionId = connection, MessageId = message, CreatedAt = clock.GetUtcNow()
        });
        foreach (var account in accounts)
        {
            if (!(await access.EvaluateAsync(account, organization, branch, ct)).IsSuccess) continue;
            db.NotificationRecipients.Add(new NotificationRecipientEntity
            {
                OrganizationId = organization, NotificationId = id, AccountId = account
            });
        }
    }
}
