using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace SalonOS.Infrastructure.Persistence.Entities.Notifications;

[Table("notifications", Schema = "public")]
[PrimaryKey(nameof(OrganizationId), nameof(Id))]
public sealed class NotificationEntity
{
    [Column("organization_id")] public Guid OrganizationId { get; set; }
    [Column("id")] public Guid Id { get; set; }
    [Column("branch_id")] public Guid? BranchId { get; set; }
    [Column("event_type")] public string EventType { get; set; } = null!;
    [Column("connection_id")] public Guid? ConnectionId { get; set; }
    [Column("message_id")] public string? MessageId { get; set; }
    [Column("created_at")] public DateTimeOffset CreatedAt { get; set; }
}

[Table("notification_recipients", Schema = "public")]
[PrimaryKey(nameof(OrganizationId), nameof(NotificationId), nameof(AccountId))]
public sealed class NotificationRecipientEntity
{
    [Column("organization_id")] public Guid OrganizationId { get; set; }
    [Column("notification_id")] public Guid NotificationId { get; set; }
    [Column("account_id")] public Guid AccountId { get; set; }
    [Column("read_at")] public DateTimeOffset? ReadAt { get; set; }
}
