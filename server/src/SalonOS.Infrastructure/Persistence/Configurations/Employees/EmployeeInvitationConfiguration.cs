using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SalonOS.Infrastructure.Persistence.Entities.Employees;
using SalonOS.Infrastructure.Persistence.Entities.Organizations;

namespace SalonOS.Infrastructure.Persistence.Configurations.Employees;

internal sealed class EmployeeInvitationConfiguration : IEntityTypeConfiguration<EmployeeInvitationEntity>
{
    public void Configure(EntityTypeBuilder<EmployeeInvitationEntity> builder)
    {
        builder.ToTable("employee_invitations", "public");
        builder.HasKey(x => new { x.OrganizationId, x.Id });
        builder.Property(x => x.OrganizationId).HasColumnName("organization_id");
        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.EmployeeId).HasColumnName("employee_id");
        builder.Property(x => x.AccountId).HasColumnName("account_id");
        builder.Property(x => x.TokenHash).HasColumnName("token_hash").HasMaxLength(64).IsFixedLength();
        builder.Property(x => x.ExpiresAt).HasColumnName("expires_at");
        builder.Property(x => x.CreatedAt).HasColumnName("created_at");
        builder.Property(x => x.AcceptedAt).HasColumnName("accepted_at");
        builder.Property(x => x.RevokedAt).HasColumnName("revoked_at");
        builder.HasIndex(x => x.TokenHash).IsUnique();
        builder.HasOne<EmployeeEntity>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.EmployeeId }).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<AccountEntity>().WithMany()
            .HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.NoAction);
    }
}
