using Microsoft.EntityFrameworkCore;
using SalonOS.Application.Abstractions.Roles;
using SalonOS.Application.Organizations.ProvisionOrganization;
using SalonOS.Domain.Authorization;
using SalonOS.Infrastructure.Persistence;
using SalonOS.Infrastructure.Persistence.Authorization;
using SalonOS.Infrastructure.Persistence.Organizations;
using SalonOS.Infrastructure.Persistence.Roles;
using Xunit;

namespace SalonOS.Infrastructure.Tests.Roles;

public sealed class RoleAdministrationTests
{
    [PostgresFact]
    public async Task CreateRoleWritesRolePermissionsAndAuditAtomically()
    {
        await using var db = new SalonOSDbContext(new DbContextOptionsBuilder<SalonOSDbContext>()
            .UseNpgsql(PostgresFactAttribute.ConnectionString).Options);
        var provisioned = await new ProvisionOrganizationHandler(new OrganizationProvisioningStore(db))
            .HandleAsync(new(Guid.NewGuid(), "Role Salon", "Main", "UTC",
                $"{Guid.NewGuid():N}@example.com"), default);
        var trace = Guid.NewGuid().ToString("N");
        var roleId = Guid.NewGuid();
        var store = new RoleMutationStore(db, new AuthorizationMutationGuard(db), TimeProvider.System);

        try
        {
            var result = await store.CreateAsync(new(
                provisioned.AccountId,
                provisioned.MemberId,
                provisioned.OrganizationId,
                roleId,
                "Receptionist",
                [PermissionCodes.CustomersView, PermissionCodes.CustomersAdd],
                trace), default);

            Assert.Equal(RoleStoreOutcome.Success, result.Outcome);
            Assert.Equal(2, await db.RolePermissions.CountAsync(x =>
                x.OrganizationId == provisioned.OrganizationId && x.RoleId == roleId));
            Assert.Single(await db.PermissionAuditEvents.Where(x => x.CorrelationId == trace).ToListAsync());
        }
        finally
        {
            await DeleteOrganizationAsync(db, provisioned.OrganizationId, provisioned.AccountId);
        }
    }

    private static async Task DeleteOrganizationAsync(
        SalonOSDbContext db, Guid organizationId, Guid accountId)
    {
        db.ChangeTracker.Clear();
        await db.PermissionAuditEvents.Where(x => x.OrganizationId == organizationId).ExecuteDeleteAsync();
        await db.RoleAssignments.Where(x => x.OrganizationId == organizationId).ExecuteDeleteAsync();
        await db.RolePermissions.Where(x => x.OrganizationId == organizationId).ExecuteDeleteAsync();
        await db.Roles.Where(x => x.OrganizationId == organizationId).ExecuteDeleteAsync();
        await db.OrganizationFeatures.Where(x => x.OrganizationId == organizationId).ExecuteDeleteAsync();
        await db.BranchMembers.Where(x => x.OrganizationId == organizationId).ExecuteDeleteAsync();
        await db.OrganizationMembers.Where(x => x.OrganizationId == organizationId).ExecuteDeleteAsync();
        await db.Branches.Where(x => x.OrganizationId == organizationId).ExecuteDeleteAsync();
        await db.Organizations.Where(x => x.Id == organizationId).ExecuteDeleteAsync();
        await db.Accounts.Where(x => x.Id == accountId).ExecuteDeleteAsync();
    }
}
