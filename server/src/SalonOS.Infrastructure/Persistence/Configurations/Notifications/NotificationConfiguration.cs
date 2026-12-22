using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SalonOS.Infrastructure.Persistence.Entities.Notifications;
using SalonOS.Infrastructure.Persistence.Entities.Gmail;
using SalonOS.Infrastructure.Persistence.Entities.Organizations;

namespace SalonOS.Infrastructure.Persistence.Configurations.Notifications;

public sealed class NotificationConfiguration : IEntityTypeConfiguration<NotificationEntity>
{
    public void Configure(EntityTypeBuilder<NotificationEntity> b)
    {
        b.HasOne<BranchEntity>().WithMany().HasForeignKey(n => new { n.OrganizationId, n.BranchId });
        b.HasOne<GmailMessage>().WithMany().HasForeignKey(n => new { n.OrganizationId, n.ConnectionId, n.MessageId });
    }
}

public sealed class NotificationRecipientConfiguration : IEntityTypeConfiguration<NotificationRecipientEntity>
{
    public void Configure(EntityTypeBuilder<NotificationRecipientEntity> b)
    {
        b.HasOne<NotificationEntity>().WithMany().HasForeignKey(n => new { n.OrganizationId, Id = n.NotificationId });
        b.HasOne<OrganizationMemberEntity>().WithMany().HasForeignKey(n => new { n.OrganizationId, n.AccountId })
            .HasPrincipalKey(n => new { n.OrganizationId, n.AccountId });
    }
}
