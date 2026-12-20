using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SalonOS.Infrastructure.Persistence.Entities.Employees;
using SalonOS.Infrastructure.Persistence.Entities.Organizations;

namespace SalonOS.Infrastructure.Persistence.Configurations.Employees;

internal sealed class EmployeeBranchAssignmentConfiguration : IEntityTypeConfiguration<EmployeeBranchAssignmentEntity>
{
    public void Configure(EntityTypeBuilder<EmployeeBranchAssignmentEntity> builder)
    {
        builder.ToTable("employee_branch_assignments", "public");
        builder.HasKey(x => new { x.OrganizationId, x.Id });
        builder.Property(x => x.OrganizationId).HasColumnName("organization_id");
        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.EmployeeId).HasColumnName("employee_id");
        builder.Property(x => x.BranchId).HasColumnName("branch_id");
        builder.Property(x => x.EffectiveFrom).HasColumnName("effective_from");
        builder.Property(x => x.EffectiveTo).HasColumnName("effective_to");
        builder.HasOne<EmployeeEntity>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.EmployeeId }).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<BranchEntity>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.BranchId }).OnDelete(DeleteBehavior.NoAction);
    }
}
