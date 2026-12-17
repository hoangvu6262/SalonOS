using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SalonOS.Domain.PayrollCodes;
using SalonOS.Infrastructure.Persistence.Entities.PayrollCodes;

namespace SalonOS.Infrastructure.Persistence.Configurations.PayrollCodes;

public sealed class PayrollRateRevisionConfiguration : IEntityTypeConfiguration<PayrollRateRevisionEntity>
{
    public void Configure(EntityTypeBuilder<PayrollRateRevisionEntity> builder)
    {
        builder.ToTable("payroll_code_revisions", "public");
        builder.HasKey(x => new { x.OrganizationId, x.PayrollCodeId, x.Id });
        builder.Property(x => x.OrganizationId).HasColumnName("organization_id");
        builder.Property(x => x.PayrollCodeId).HasColumnName("payroll_code_id");
        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.EmploymentType).HasColumnName("employment_type").HasConversion(
            value => PayrollCodeValues.Format(value), value => PayrollCodeValues.ParseEmploymentType(value)!.Value);
        builder.Property(x => x.EffectiveFrom).HasColumnName("effective_from");
        builder.Property(x => x.Currency).HasColumnName("currency").HasMaxLength(PayrollRateTerms.CurrencyLength);
        Amount(builder.Property(x => x.MonthlyAmount), "monthly_amount");
        Amount(builder.Property(x => x.HourlyAmount), "hourly_amount");
        Amount(builder.Property(x => x.OvertimeAmountPerHour), "overtime_amount_per_hour");
        Amount(builder.Property(x => x.CommissionValue), "commission_value");
        builder.Property(x => x.CommissionMode).HasColumnName("commission_mode").HasConversion(
            value => PayrollCodeValues.Format(value), value => PayrollCodeValues.ParseCommissionMode(value)!.Value);
    }

    private static void Amount(PropertyBuilder<decimal?> property, string column) =>
        property.HasColumnName(column).HasPrecision(PayrollRateTerms.AmountPrecision, PayrollRateTerms.AmountScale);
}
