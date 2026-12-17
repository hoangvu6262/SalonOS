using Microsoft.EntityFrameworkCore;
using SalonOS.Application.Abstractions.RoleAssignments;
using SalonOS.Application.Organizations.ProvisionOrganization;
using SalonOS.Infrastructure.Persistence;
using SalonOS.Infrastructure.Persistence.Authorization;
using SalonOS.Infrastructure.Persistence.Organizations;
using SalonOS.Infrastructure.Persistence.RoleAssignments;
using Xunit;

namespace SalonOS.Infrastructure.Tests.RoleAssignments;

public sealed class RoleAssignmentTests
{
    [PostgresFact]
    public async Task RemovingOnlyOrganizationAdministratorRollsBackWithoutAudit()
    {
        await using var db = new SalonOSDbContext(new DbContextOptionsBuilder<SalonOSDbContext>()
            .UseNpgsql(PostgresFactAttribute.ConnectionString).Options);
        var provisioned = await new ProvisionOrganizationHandler(new OrganizationProvisioningStore(db))
            .HandleAsync(new(Guid.NewGuid(), "Assignment Salon", "Main", "UTC",
                $"{Guid.NewGuid():N}@example.com"), default);
        var assignment = await db.RoleAssignments.SingleAsync(x =>
            x.OrganizationId == provisioned.OrganizationId && x.MemberId == provisioned.MemberId &&
            x.BranchId == null);
        var trace = Guid.NewGuid().ToString("N");
        var store = new RoleAssignmentStore(db, new AuthorizationMutationGuard(db), TimeProvider.System);

        try
        {
            var result = await store.RemoveAsync(new(
                provisioned.AccountId, provisioned.MemberId, provisioned.OrganizationId,
                assignment.Id, assignment.Version, trace), default);

            Assert.Equal(RoleAssignmentStoreOutcome.LastAdministrator, result.Outcome);
            db.ChangeTracker.Clear();
            Assert.NotNull(await db.RoleAssignments.FindAsync(provisioned.OrganizationId, assignment.Id));
            Assert.False(await db.PermissionAuditEvents.AnyAsync(x => x.CorrelationId == trace));
        }
        finally
        {
            db.ChangeTracker.Clear();
            await db.PermissionAuditEvents.Where(x => x.OrganizationId == provisioned.OrganizationId).ExecuteDeleteAsync();
            await db.RoleAssignments.Where(x => x.OrganizationId == provisioned.OrganizationId).ExecuteDeleteAsync();
            await db.RolePermissions.Where(x => x.OrganizationId == provisioned.OrganizationId).ExecuteDeleteAsync();
            await db.Roles.Where(x => x.OrganizationId == provisioned.OrganizationId).ExecuteDeleteAsync();
            await db.OrganizationFeatures.Where(x => x.OrganizationId == provisioned.OrganizationId).ExecuteDeleteAsync();
            await db.BranchMembers.Where(x => x.OrganizationId == provisioned.OrganizationId).ExecuteDeleteAsync();
            await db.OrganizationMembers.Where(x => x.OrganizationId == provisioned.OrganizationId).ExecuteDeleteAsync();
            await db.Branches.Where(x => x.OrganizationId == provisioned.OrganizationId).ExecuteDeleteAsync();
            await db.Organizations.Where(x => x.Id == provisioned.OrganizationId).ExecuteDeleteAsync();
            await db.Accounts.Where(x => x.Id == provisioned.AccountId).ExecuteDeleteAsync();
        }
    }
}
