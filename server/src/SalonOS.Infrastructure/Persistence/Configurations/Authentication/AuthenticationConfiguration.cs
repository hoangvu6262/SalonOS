using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SalonOS.Infrastructure.Persistence.Entities.Authentication;
using SalonOS.Infrastructure.Persistence.Entities.Organizations;

namespace SalonOS.Infrastructure.Persistence.Configurations.Authentication;

internal sealed class AccountCredentialConfiguration : IEntityTypeConfiguration<AccountCredentialEntity>
{
    public void Configure(EntityTypeBuilder<AccountCredentialEntity> builder)
    {
        builder.ToTable("account_credentials", "public");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.AccountId).HasColumnName("account_id");
        builder.Property(x => x.PasswordHash).HasColumnName("password_hash");
        builder.HasIndex(x => x.AccountId).IsUnique();
        builder.HasOne<AccountEntity>().WithOne().HasForeignKey<AccountCredentialEntity>(x => x.AccountId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class LoginSessionConfiguration : IEntityTypeConfiguration<LoginSessionEntity>
{
    public void Configure(EntityTypeBuilder<LoginSessionEntity> builder)
    {
        builder.ToTable("login_sessions", "public");
        builder.HasKey(x => x.TokenHash);
        builder.Property(x => x.TokenHash).HasColumnName("token_hash");
        builder.Property(x => x.CredentialId).HasColumnName("credential_id");
        builder.Property(x => x.ExpiresAt).HasColumnName("expires_at");
        builder.HasIndex(x => x.CredentialId);
        builder.HasIndex(x => x.ExpiresAt);
        builder.HasOne<AccountCredentialEntity>().WithMany().HasForeignKey(x => x.CredentialId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
