using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SalonOS.Infrastructure.Persistence.Entities.Organizations;

namespace SalonOS.Infrastructure.Persistence.Configurations.Organizations;

internal sealed class OrganizationConfiguration : IEntityTypeConfiguration<OrganizationEntity>
{
    public void Configure(EntityTypeBuilder<OrganizationEntity> builder)
    {
        builder.ToTable("organizations", "public");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.Name).HasColumnName("name");
    }
}

internal sealed class AccountConfiguration : IEntityTypeConfiguration<AccountEntity>
{
    public void Configure(EntityTypeBuilder<AccountEntity> builder)
    {
        builder.ToTable("accounts", "public");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.Email).HasColumnName("email");
        builder.HasIndex(x => x.Email).IsUnique();
    }
}

internal sealed class BranchConfiguration : IEntityTypeConfiguration<BranchEntity>
{
    public void Configure(EntityTypeBuilder<BranchEntity> builder)
    {
        builder.ToTable("branches", "public");
        builder.HasKey(x => new { x.OrganizationId, x.Id });
        builder.Property(x => x.OrganizationId).HasColumnName("organization_id");
        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.Name).HasColumnName("name");
        builder.Property(x => x.TimeZone).HasColumnName("time_zone");
        builder.HasIndex(x => new { x.OrganizationId, x.Name }).IsUnique();
        builder.HasOne<OrganizationEntity>().WithMany()
            .HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.NoAction);
    }
}

internal sealed class OrganizationMemberConfiguration : IEntityTypeConfiguration<OrganizationMemberEntity>
{
    public void Configure(EntityTypeBuilder<OrganizationMemberEntity> builder)
    {
        builder.ToTable("organization_members", "public");
        builder.HasKey(x => new { x.OrganizationId, x.Id });
        builder.Property(x => x.OrganizationId).HasColumnName("organization_id");
        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.AccountId).HasColumnName("account_id");
        builder.Property(x => x.IsActive).HasColumnName("is_active").HasDefaultValue(true);
        builder.Property(x => x.IsInitialAdministrator).HasColumnName("is_initial_administrator").HasDefaultValue(false);
        builder.HasIndex(x => new { x.OrganizationId, x.AccountId }).IsUnique();
        builder.HasIndex(x => x.OrganizationId).IsUnique().HasFilter("is_initial_administrator");
        builder.HasOne<OrganizationEntity>().WithMany()
            .HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<AccountEntity>().WithMany()
            .HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.NoAction);
    }
}

internal sealed class BranchMemberConfiguration : IEntityTypeConfiguration<BranchMemberEntity>
{
    public void Configure(EntityTypeBuilder<BranchMemberEntity> builder)
    {
        builder.ToTable("branch_members", "public");
        builder.HasKey(x => new { x.OrganizationId, x.BranchId, x.MemberId });
        builder.Property(x => x.OrganizationId).HasColumnName("organization_id");
        builder.Property(x => x.BranchId).HasColumnName("branch_id");
        builder.Property(x => x.MemberId).HasColumnName("member_id");
        builder.HasOne<BranchEntity>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.BranchId }).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<OrganizationMemberEntity>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.MemberId }).OnDelete(DeleteBehavior.NoAction);
    }
}
