using Microsoft.EntityFrameworkCore;
using SalonOS.Infrastructure.Persistence.Entities.Authentication;
using SalonOS.Infrastructure.Persistence.Entities.Organizations;

namespace SalonOS.Infrastructure.Persistence;

public sealed class SalonOSDbContext(DbContextOptions<SalonOSDbContext> options) : DbContext(options)
{
    public DbSet<OrganizationEntity> Organizations => Set<OrganizationEntity>();
    public DbSet<AccountEntity> Accounts => Set<AccountEntity>();
    public DbSet<AccountCredentialEntity> AccountCredentials => Set<AccountCredentialEntity>();
    public DbSet<LoginSessionEntity> LoginSessions => Set<LoginSessionEntity>();
    public DbSet<BranchEntity> Branches => Set<BranchEntity>();
    public DbSet<OrganizationMemberEntity> OrganizationMembers => Set<OrganizationMemberEntity>();
    public DbSet<BranchMemberEntity> BranchMembers => Set<BranchMemberEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SalonOSDbContext).Assembly);
}
