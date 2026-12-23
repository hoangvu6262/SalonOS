using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SalonOS.Infrastructure.Persistence.Entities.Gmail;
using SalonOS.Infrastructure.Persistence.Entities.Catalogs;
using SalonOS.Infrastructure.Persistence.Entities.Employees;
using SalonOS.Infrastructure.Persistence.Entities.Organizations;

namespace SalonOS.Infrastructure.Persistence.Configurations.Gmail;

public sealed class GmailBookingSourceConfiguration : IEntityTypeConfiguration<GmailBookingSource>
{
    public void Configure(EntityTypeBuilder<GmailBookingSource> builder)
    {
        builder.HasOne<GmailConnection>().WithMany().HasForeignKey(x => new { x.OrganizationId, x.ConnectionId });
        builder.HasOne<CustomerSourceEntity>().WithMany().HasForeignKey(x => new { x.OrganizationId, x.CustomerSourceId });
    }
}

public sealed class GmailBranchMappingConfiguration : IEntityTypeConfiguration<GmailBranchMapping>
{
    public void Configure(EntityTypeBuilder<GmailBranchMapping> builder)
    {
        builder.HasOne<GmailBookingSource>().WithMany().HasForeignKey(x => new { x.OrganizationId, x.ConnectionId, x.Provider });
        builder.HasOne<BranchEntity>().WithMany().HasForeignKey(x => new { x.OrganizationId, x.BranchId });
        builder.HasIndex(x => new { x.OrganizationId, x.ConnectionId, x.Provider, x.StoreId }).IsUnique();
    }
}

public sealed class GmailStaffAliasConfiguration : IEntityTypeConfiguration<GmailStaffAlias>
{
    public void Configure(EntityTypeBuilder<GmailStaffAlias> builder)
    {
        builder.HasOne<GmailBookingSource>().WithMany().HasForeignKey(x => new { x.OrganizationId, x.ConnectionId, x.Provider });
        builder.HasOne<EmployeeEntity>().WithMany().HasForeignKey(x => new { x.OrganizationId, x.EmployeeId });
    }
}
