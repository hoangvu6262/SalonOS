using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SalonOS.Infrastructure.Persistence.Entities.Authorization;
using SalonOS.Infrastructure.Persistence.Entities.Organizations;

namespace SalonOS.Infrastructure.Persistence.Configurations.Authorization;

internal sealed class FeatureConfiguration : IEntityTypeConfiguration<FeatureEntity>
{
    public void Configure(EntityTypeBuilder<FeatureEntity> builder)
    {
        builder.ToTable("features", "public");
        builder.HasKey(x => x.Code);
        builder.Property(x => x.Code).HasColumnName("code");
        builder.Property(x => x.DisplayKey).HasColumnName("display_key");
        builder.Property(x => x.IsToggleable).HasColumnName("is_toggleable");
        builder.HasIndex(x => x.DisplayKey).IsUnique();
    }
}

internal sealed class PermissionConfiguration : IEntityTypeConfiguration<PermissionEntity>
{
    public void Configure(EntityTypeBuilder<PermissionEntity> builder)
    {
        builder.ToTable("permissions", "public");
        builder.HasKey(x => x.Code);
        builder.Property(x => x.Code).HasColumnName("code");
        builder.Property(x => x.FeatureCode).HasColumnName("feature_code");
        builder.Property(x => x.DisplayKey).HasColumnName("display_key");
        builder.HasIndex(x => x.DisplayKey).IsUnique();
        builder.HasOne<FeatureEntity>().WithMany().HasForeignKey(x => x.FeatureCode)
            .OnDelete(DeleteBehavior.NoAction);
    }
}

internal sealed class OrganizationFeatureConfiguration : IEntityTypeConfiguration<OrganizationFeatureEntity>
{
    public void Configure(EntityTypeBuilder<OrganizationFeatureEntity> builder)
    {
        builder.ToTable("organization_features", "public");
        builder.HasKey(x => new { x.OrganizationId, x.FeatureCode });
        builder.Property(x => x.OrganizationId).HasColumnName("organization_id");
        builder.Property(x => x.FeatureCode).HasColumnName("feature_code");
        builder.Property(x => x.IsEnabled).HasColumnName("is_enabled");
        builder.Property(x => x.Version).HasColumnName("version").HasDefaultValue(1L);
        builder.HasOne<OrganizationEntity>().WithMany().HasForeignKey(x => x.OrganizationId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<FeatureEntity>().WithMany().HasForeignKey(x => x.FeatureCode)
            .OnDelete(DeleteBehavior.NoAction);
    }
}

internal sealed class RoleConfiguration : IEntityTypeConfiguration<RoleEntity>
{
    public void Configure(EntityTypeBuilder<RoleEntity> builder)
    {
        builder.ToTable("roles", "public");
        builder.HasKey(x => new { x.OrganizationId, x.Id });
        builder.Property(x => x.OrganizationId).HasColumnName("organization_id");
        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.Name).HasColumnName("name");
        builder.Property(x => x.NormalizedName).HasColumnName("normalized_name");
        builder.Property(x => x.TemplateCode).HasColumnName("template_code");
        builder.Property(x => x.IsActive).HasColumnName("is_active").HasDefaultValue(true);
        builder.Property(x => x.Version).HasColumnName("version").HasDefaultValue(1L);
        builder.HasIndex(x => new { x.OrganizationId, x.NormalizedName }).IsUnique();
        builder.HasIndex(x => new { x.OrganizationId, x.TemplateCode }).IsUnique();
        builder.HasOne<OrganizationEntity>().WithMany().HasForeignKey(x => x.OrganizationId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}

internal sealed class RolePermissionConfiguration : IEntityTypeConfiguration<RolePermissionEntity>
{
    public void Configure(EntityTypeBuilder<RolePermissionEntity> builder)
    {
        builder.ToTable("role_permissions", "public");
        builder.HasKey(x => new { x.OrganizationId, x.RoleId, x.PermissionCode });
        builder.Property(x => x.OrganizationId).HasColumnName("organization_id");
        builder.Property(x => x.RoleId).HasColumnName("role_id");
        builder.Property(x => x.PermissionCode).HasColumnName("permission_code");
        builder.HasOne<RoleEntity>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, Id = x.RoleId }).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<PermissionEntity>().WithMany().HasForeignKey(x => x.PermissionCode)
            .OnDelete(DeleteBehavior.NoAction);
    }
}

internal sealed class RoleAssignmentConfiguration : IEntityTypeConfiguration<RoleAssignmentEntity>
{
    public void Configure(EntityTypeBuilder<RoleAssignmentEntity> builder)
    {
        builder.ToTable("role_assignments", "public");
        builder.HasKey(x => new { x.OrganizationId, x.Id });
        builder.Property(x => x.OrganizationId).HasColumnName("organization_id");
        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.MemberId).HasColumnName("member_id");
        builder.Property(x => x.RoleId).HasColumnName("role_id");
        builder.Property(x => x.BranchId).HasColumnName("branch_id");
        builder.Property(x => x.Version).HasColumnName("version").HasDefaultValue(1L);
        builder.HasIndex(x => new { x.OrganizationId, x.MemberId }).IsUnique()
            .HasFilter("branch_id IS NULL");
        builder.HasIndex(x => new { x.OrganizationId, x.MemberId, x.BranchId }).IsUnique()
            .HasFilter("branch_id IS NOT NULL");
        builder.HasOne<OrganizationMemberEntity>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, Id = x.MemberId }).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<RoleEntity>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, Id = x.RoleId }).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<BranchEntity>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, Id = x.BranchId }).OnDelete(DeleteBehavior.NoAction);
    }
}

internal sealed class PermissionAuditEventConfiguration : IEntityTypeConfiguration<PermissionAuditEventEntity>
{
    public void Configure(EntityTypeBuilder<PermissionAuditEventEntity> builder)
    {
        builder.ToTable("permission_audit_events", "public");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.OrganizationId).HasColumnName("organization_id");
        builder.Property(x => x.OccurredAt).HasColumnName("occurred_at");
        builder.Property(x => x.ActorAccountId).HasColumnName("actor_account_id");
        builder.Property(x => x.ActorMemberId).HasColumnName("actor_member_id");
        builder.Property(x => x.ActionCode).HasColumnName("action_code");
        builder.Property(x => x.TargetType).HasColumnName("target_type");
        builder.Property(x => x.TargetId).HasColumnName("target_id");
        builder.Property(x => x.BeforeState).HasColumnName("before_state").HasColumnType("jsonb");
        builder.Property(x => x.AfterState).HasColumnName("after_state").HasColumnType("jsonb");
        builder.Property(x => x.CorrelationId).HasColumnName("correlation_id");
        builder.HasIndex(x => new { x.OrganizationId, x.OccurredAt, x.Id });
        builder.HasOne<OrganizationMemberEntity>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, Id = x.ActorMemberId, AccountId = x.ActorAccountId })
            .HasPrincipalKey(x => new { x.OrganizationId, x.Id, x.AccountId })
            .OnDelete(DeleteBehavior.NoAction);
    }
}
