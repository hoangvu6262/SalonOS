using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SalonOS.Domain.Catalogs;
using SalonOS.Infrastructure.Persistence.Entities.Catalogs;

namespace SalonOS.Infrastructure.Persistence.Configurations.Catalogs;

public sealed class CustomerSourceConfiguration : IEntityTypeConfiguration<CustomerSourceEntity>
{
    public void Configure(EntityTypeBuilder<CustomerSourceEntity> builder)
    {
        builder.ToTable("customer_sources", "public");
        builder.HasKey(x => new { x.OrganizationId, x.Id });
        builder.Property(x => x.OrganizationId).HasColumnName("organization_id");
        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.Name).HasColumnName("name").HasMaxLength(CatalogDefinition.NameLimit);
        builder.Property(x => x.NormalizedName).HasColumnName("normalized_name").HasComputedColumnSql("upper(name)", stored: true);
        builder.Property(x => x.Note).HasColumnName("note").HasMaxLength(CatalogDefinition.NoteLimit);
        builder.Property(x => x.Percentage).HasColumnName("percentage").HasColumnType("numeric");
        builder.Property(x => x.FixedFee).HasColumnName("fixed_fee").HasColumnType("numeric");
        builder.Property(x => x.Currency).HasColumnName("currency").HasMaxLength(CatalogDefinition.CurrencyLength);
        builder.Property(x => x.IsActive).HasColumnName("is_active");
        builder.Property(x => x.Version).HasColumnName("version").IsConcurrencyToken();
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
    }
}
