using Microsoft.EntityFrameworkCore;
using SalonOS.Infrastructure.Persistence.Entities.Catalogs;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SalonOS.Infrastructure.Persistence.Entities.Appointments;
using SalonOS.Infrastructure.Persistence.Entities.Customers;
using SalonOS.Infrastructure.Persistence.Entities.Employees;
using SalonOS.Infrastructure.Persistence.Entities.Organizations;
using SalonOS.Infrastructure.Persistence.Entities.Services;

namespace SalonOS.Infrastructure.Persistence.Configurations.Appointments;

internal sealed class AppointmentEntityConfiguration : IEntityTypeConfiguration<AppointmentEntity>
{
    public void Configure(EntityTypeBuilder<AppointmentEntity> builder)
    {
        builder.HasIndex(x => new { x.OrganizationId, x.BranchId, x.RequestId }).IsUnique();
        builder.HasOne<BranchEntity>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.BranchId })
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<CustomerSourceEntity>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.BookingSourceId })
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<CustomerEntity>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.BranchId, x.CustomerId })
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<EmployeeEntity>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.EmployeeId })
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<OrganizationMemberEntity>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.CreatedByMemberId })
            .OnDelete(DeleteBehavior.NoAction);
    }
}

internal sealed class AppointmentServiceEntityConfiguration : IEntityTypeConfiguration<AppointmentServiceEntity>
{
    public void Configure(EntityTypeBuilder<AppointmentServiceEntity> builder)
    {
        builder.HasIndex(x => new { x.OrganizationId, x.BranchId, x.AppointmentId, x.SortOrder }).IsUnique();
        builder.HasOne<AppointmentEntity>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.BranchId, x.AppointmentId })
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<BranchServiceEntity>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.BranchId, x.ServiceId })
            .OnDelete(DeleteBehavior.NoAction);
    }
}

internal sealed class AppointmentHistoryEntityConfiguration : IEntityTypeConfiguration<AppointmentHistoryEntity>
{
    public void Configure(EntityTypeBuilder<AppointmentHistoryEntity> builder)
    {
        builder.HasOne<AppointmentEntity>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.BranchId, x.AppointmentId })
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<OrganizationMemberEntity>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.ActorMemberId })
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<EmployeeEntity>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.PreviousEmployeeId })
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<EmployeeEntity>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.NewEmployeeId })
            .OnDelete(DeleteBehavior.NoAction);
    }
}
