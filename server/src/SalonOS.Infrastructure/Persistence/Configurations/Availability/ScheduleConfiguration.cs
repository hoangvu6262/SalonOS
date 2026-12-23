using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SalonOS.Infrastructure.Persistence.Entities.Availability;
using SalonOS.Infrastructure.Persistence.Entities.Organizations;
using SalonOS.Infrastructure.Persistence.Entities.Employees;

namespace SalonOS.Infrastructure.Persistence.Configurations.Availability;

internal sealed class EmployeeWorkingHoursEntityConfiguration : IEntityTypeConfiguration<EmployeeWorkingHoursEntity>
{
    public void Configure(EntityTypeBuilder<EmployeeWorkingHoursEntity> builder)
    {
        builder.HasOne<BranchEntity>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.BranchId })
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<EmployeeEntity>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.EmployeeId })
            .OnDelete(DeleteBehavior.NoAction);
    }
}

internal sealed class EmployeeScheduleExceptionEntityConfiguration : IEntityTypeConfiguration<EmployeeScheduleExceptionEntity>
{
    public void Configure(EntityTypeBuilder<EmployeeScheduleExceptionEntity> builder)
    {
        builder.HasOne<BranchEntity>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.BranchId })
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<EmployeeEntity>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.EmployeeId })
            .OnDelete(DeleteBehavior.NoAction);
    }
}

internal sealed class EmployeeScheduleExceptionPeriodEntityConfiguration : IEntityTypeConfiguration<EmployeeScheduleExceptionPeriodEntity>
{
    public void Configure(EntityTypeBuilder<EmployeeScheduleExceptionPeriodEntity> builder)
    {
        builder.HasOne<EmployeeScheduleExceptionEntity>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.BranchId, x.EmployeeId, x.Day })
            .OnDelete(DeleteBehavior.Cascade);
    }
}
