using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SalonOS.Infrastructure.Persistence.Entities.Gmail;

namespace SalonOS.Infrastructure.Persistence.Configurations.Gmail;

public sealed class GmailConnectionConfiguration : IEntityTypeConfiguration<GmailConnection>
{
    public void Configure(EntityTypeBuilder<GmailConnection> b)
    {
        b.Property(x => x.Status).HasConversion<string>();
        b.Property(x => x.Version).IsConcurrencyToken();
        b.HasOne<Entities.Organizations.BranchEntity>().WithMany().HasForeignKey(x => new { x.OrganizationId, x.BranchId });
    }
}

public sealed class GmailCredentialConfiguration : IEntityTypeConfiguration<GmailCredential>
{
    public void Configure(EntityTypeBuilder<GmailCredential> b)
    {
        b.HasOne<GmailConnection>().WithMany().HasForeignKey(x => new { x.OrganizationId, x.ConnectionId });
    }
}

public sealed class GmailRunConfiguration : IEntityTypeConfiguration<GmailRun>
{
    public void Configure(EntityTypeBuilder<GmailRun> b)
    {
        b.Property(x => x.Lease).IsConcurrencyToken();
        b.Property(x => x.Status).HasConversion<string>();
        b.HasOne<GmailConnection>().WithMany().HasForeignKey(x => new { x.OrganizationId, x.ConnectionId });
    }
}

public sealed class GmailMessageConfiguration : IEntityTypeConfiguration<GmailMessage>
{
    public void Configure(EntityTypeBuilder<GmailMessage> b)
    {
        b.Property(x => x.Status).HasConversion<string>();
        b.HasOne<GmailConnection>().WithMany().HasForeignKey(x => new { x.OrganizationId, x.ConnectionId });
    }
}
