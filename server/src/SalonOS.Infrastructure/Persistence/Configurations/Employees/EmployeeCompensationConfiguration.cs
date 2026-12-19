using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SalonOS.Domain.PayrollCodes;
using SalonOS.Infrastructure.Persistence.Entities.Employees;
using SalonOS.Infrastructure.Persistence.Entities.PayrollCodes;

namespace SalonOS.Infrastructure.Persistence.Configurations.Employees;

internal sealed class EmployeeCompensationConfiguration : IEntityTypeConfiguration<EmployeeCompensationEntity>
{
    public void Configure(EntityTypeBuilder<EmployeeCompensationEntity> builder)
    {
        builder.ToTable("employee_compensation_assignments", "public");
        builder.HasKey(x => new { x.OrganizationId, x.Id });
        builder.Property(x => x.OrganizationId).HasColumnName("organization_id");
        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.EmployeeId).HasColumnName("employee_id");
        builder.Property(x => x.PayrollCodeId).HasColumnName("payroll_code_id");
        builder.Property(x => x.PayrollRateRevisionId).HasColumnName("payroll_rate_revision_id");
        builder.Property(x => x.EffectiveFrom).HasColumnName("effective_from");
        builder.Property(x => x.EffectiveTo).HasColumnName("effective_to");
        builder.Property(x => x.TravelAllowance).HasColumnName("travel_allowance")
            .HasPrecision(PayrollRateTerms.AmountPrecision, PayrollRateTerms.AmountScale);
        builder.HasOne<EmployeeEntity>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.EmployeeId }).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<PayrollRateRevisionEntity>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.PayrollCodeId, Id = x.PayrollRateRevisionId })
            .OnDelete(DeleteBehavior.NoAction);
    }
}
