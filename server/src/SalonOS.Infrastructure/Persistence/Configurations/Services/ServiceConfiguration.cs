using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SalonOS.Infrastructure.Persistence.Entities.Services;
using SalonOS.Infrastructure.Persistence.Entities.Organizations;
using SalonOS.Infrastructure.Persistence.Entities.Employees;

namespace SalonOS.Infrastructure.Persistence.Configurations.Services;

internal sealed class ServiceEntityConfiguration : IEntityTypeConfiguration<ServiceEntity>
{
    public void Configure(EntityTypeBuilder<ServiceEntity> builder)
    {
        builder.HasOne<OrganizationEntity>().WithMany()
            .HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.NoAction);
    }
}

internal sealed class BranchServiceEntityConfiguration : IEntityTypeConfiguration<BranchServiceEntity>
{
    public void Configure(EntityTypeBuilder<BranchServiceEntity> builder)
    {
        builder.HasOne<BranchEntity>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.BranchId })
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<ServiceEntity>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.ServiceId })
            .OnDelete(DeleteBehavior.NoAction);
    }
}

internal sealed class EmployeeServiceEntityConfiguration : IEntityTypeConfiguration<EmployeeServiceEntity>
{
    public void Configure(EntityTypeBuilder<EmployeeServiceEntity> builder)
    {
        builder.HasOne<BranchServiceEntity>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.BranchId, x.ServiceId })
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<EmployeeEntity>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.EmployeeId })
            .OnDelete(DeleteBehavior.NoAction);
    }
}

internal sealed class OrganizationBookingSettingsEntityConfiguration : IEntityTypeConfiguration<OrganizationBookingSettingsEntity>
{
    public void Configure(EntityTypeBuilder<OrganizationBookingSettingsEntity> builder)
    {
        builder.HasOne<OrganizationEntity>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.NoAction);
    }
}

internal sealed class BranchBookingSettingsEntityConfiguration : IEntityTypeConfiguration<BranchBookingSettingsEntity>
{
    public void Configure(EntityTypeBuilder<BranchBookingSettingsEntity> builder)
    {
        builder.HasOne<BranchEntity>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.BranchId })
            .OnDelete(DeleteBehavior.NoAction);
    }
}
