using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SalonOS.Infrastructure.Persistence.Entities.Employees;
using SalonOS.Infrastructure.Persistence.Entities.Organizations;

namespace SalonOS.Infrastructure.Persistence.Configurations.Employees;

internal sealed class OrganizationEmployeeCounterConfiguration : IEntityTypeConfiguration<OrganizationEmployeeCounterEntity>
{
    public void Configure(EntityTypeBuilder<OrganizationEmployeeCounterEntity> builder)
    {
        builder.ToTable("organization_employee_counters", "public");
        builder.HasKey(x => x.OrganizationId);
        builder.Property(x => x.OrganizationId).HasColumnName("organization_id");
        builder.Property(x => x.NextValue).HasColumnName("next_value");
    }
}

internal sealed class EmployeeConfiguration : IEntityTypeConfiguration<EmployeeEntity>
{
    public void Configure(EntityTypeBuilder<EmployeeEntity> builder)
    {
        builder.ToTable("employees", "public");
        builder.HasKey(x => new { x.OrganizationId, x.Id });
        builder.Property(x => x.OrganizationId).HasColumnName("organization_id");
        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.MemberId).HasColumnName("member_id");
        builder.Property(x => x.EmployeeCode).HasColumnName("employee_code").HasMaxLength(32);
        builder.Property(x => x.FullName).HasColumnName("full_name").HasMaxLength(160);
        builder.Property(x => x.Phone).HasColumnName("phone").HasMaxLength(40);
        builder.Property(x => x.StartDate).HasColumnName("start_date");
        builder.Property(x => x.TerminationDate).HasColumnName("termination_date");
        builder.Property(x => x.Version).HasColumnName("version");
        builder.HasIndex(x => new { x.OrganizationId, x.MemberId }).IsUnique();
        builder.HasIndex(x => new { x.OrganizationId, x.EmployeeCode }).IsUnique();
        builder.HasOne<OrganizationMemberEntity>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.MemberId }).OnDelete(DeleteBehavior.NoAction);
    }
}
