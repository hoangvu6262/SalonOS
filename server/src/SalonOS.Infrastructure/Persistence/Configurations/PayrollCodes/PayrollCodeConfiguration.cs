using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SalonOS.Domain.PayrollCodes;
using SalonOS.Infrastructure.Persistence.Entities.PayrollCodes;

namespace SalonOS.Infrastructure.Persistence.Configurations.PayrollCodes;

public sealed class PayrollCodeConfiguration : IEntityTypeConfiguration<PayrollCodeEntity>
{
    public void Configure(EntityTypeBuilder<PayrollCodeEntity> builder)
    {
        builder.ToTable("payroll_codes", "public");
        builder.HasKey(x => new { x.OrganizationId, x.Id });
        builder.Property(x => x.OrganizationId).HasColumnName("organization_id");
        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.Code).HasColumnName("code").HasMaxLength(PayrollCodeDefinition.CodeLimit);
        builder.Property(x => x.Description).HasColumnName("description").HasMaxLength(PayrollCodeDefinition.DescriptionLimit);
        builder.Property(x => x.EmploymentType).HasColumnName("employment_type").HasConversion(
            value => PayrollCodeValues.Format(value), value => PayrollCodeValues.ParseEmploymentType(value)!.Value);
        builder.Property(x => x.IsActive).HasColumnName("is_active");
        builder.Property(x => x.Version).HasColumnName("version").IsConcurrencyToken();
    }
}
