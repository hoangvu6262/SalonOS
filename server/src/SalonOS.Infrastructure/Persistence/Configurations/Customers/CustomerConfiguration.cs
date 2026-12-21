using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SalonOS.Infrastructure.Persistence.Entities.Customers;
using SalonOS.Infrastructure.Persistence.Entities.Employees;
using SalonOS.Infrastructure.Persistence.Entities.Organizations;
using SalonOS.Infrastructure.Persistence.Entities.Catalogs;

namespace SalonOS.Infrastructure.Persistence.Configurations.Customers;

public sealed class CustomerConfiguration : IEntityTypeConfiguration<CustomerEntity>, IEntityTypeConfiguration<CustomerEmployeeEntity>
{
    public void Configure(EntityTypeBuilder<CustomerEntity> b)
    {
        b.ToTable("customers", "public");
        b.HasKey(x => new { x.OrganizationId, x.BranchId, x.Id });
        b.HasOne<BranchEntity>().WithMany().HasForeignKey(x => new { x.OrganizationId, x.BranchId });
        b.HasOne<CustomerSourceEntity>().WithMany().HasForeignKey(x => new { x.OrganizationId, x.AcquisitionSourceId });
        b.Property(x => x.OrganizationId).HasColumnName("organization_id");
        b.Property(x => x.BranchId).HasColumnName("branch_id");
        b.Property(x => x.Id).HasColumnName("id");
        b.Property(x => x.FullName).HasColumnName("full_name");
        b.Property(x => x.Phone).HasColumnName("phone");
        b.Property(x => x.Email).HasColumnName("email");
        b.Property(x => x.AcquisitionSourceId).HasColumnName("acquisition_source_id");
        b.Property(x => x.Code).HasColumnName("customer_code").UseIdentityAlwaysColumn();
        b.Property(x => x.NormalizedPhone).HasColumnName("normalized_phone").HasComputedColumnSql("regexp_replace(phone, '[[:space:]().-]', '', 'g')", stored: true);
        b.Property(x => x.NormalizedEmail).HasColumnName("normalized_email").HasComputedColumnSql("lower(email)", stored: true);
        b.Property(x => x.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
    }

    public void Configure(EntityTypeBuilder<CustomerEmployeeEntity> b)
    {
        b.ToTable("customer_employees", "public");
        b.HasKey(x => new { x.OrganizationId, x.BranchId, x.CustomerId, x.EmployeeId });
        b.Property(x => x.OrganizationId).HasColumnName("organization_id");
        b.Property(x => x.BranchId).HasColumnName("branch_id");
        b.Property(x => x.CustomerId).HasColumnName("customer_id");
        b.Property(x => x.EmployeeId).HasColumnName("employee_id");
        b.HasOne<CustomerEntity>().WithMany(x => x.Assignments)
            .HasForeignKey(x => new { x.OrganizationId, x.BranchId, x.CustomerId });
        b.HasOne<EmployeeEntity>().WithMany().HasForeignKey(x => new { x.OrganizationId, x.EmployeeId });
    }
}
