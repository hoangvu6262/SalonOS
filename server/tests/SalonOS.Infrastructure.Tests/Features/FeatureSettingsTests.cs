using Microsoft.EntityFrameworkCore;
using SalonOS.Application.Abstractions.Features;
using SalonOS.Application.Organizations.ProvisionOrganization;
using SalonOS.Domain.Authorization;
using SalonOS.Infrastructure.Persistence;
using SalonOS.Infrastructure.Persistence.Authorization;
using SalonOS.Infrastructure.Persistence.Features;
using SalonOS.Infrastructure.Persistence.Organizations;
using SalonOS.Infrastructure.Persistence.PermissionAudit;
using Xunit;

namespace SalonOS.Infrastructure.Tests.Features;

public sealed class FeatureSettingsTests
{
    [PostgresFact]
    public async Task FeatureChangeIsVersionedAndAudited()
    {
        await using var db = new SalonOSDbContext(new DbContextOptionsBuilder<SalonOSDbContext>()
            .UseNpgsql(PostgresFactAttribute.ConnectionString).Options);
        var provisioned = await new ProvisionOrganizationHandler(new OrganizationProvisioningStore(db))
            .HandleAsync(new(Guid.NewGuid(), "Feature Salon", "Main", "UTC",
                $"{Guid.NewGuid():N}@example.com"), default);
        var feature = await db.OrganizationFeatures.SingleAsync(x =>
            x.OrganizationId == provisioned.OrganizationId && x.FeatureCode == FeatureCodes.Customers);
        var trace = Guid.NewGuid().ToString("N");
        try
        {
            var store = new FeatureStore(db, new AuthorizationMutationGuard(db), TimeProvider.System);
            var result = await store.SetAsync(new(
                provisioned.AccountId, provisioned.MemberId, provisioned.OrganizationId,
                FeatureCodes.Customers, false, feature.Version, trace), default);

            Assert.Equal(FeatureStoreOutcome.Success, result.Outcome);
            Assert.False(result.Feature!.IsEnabled);
            Assert.Single(await db.PermissionAuditEvents.Where(x => x.CorrelationId == trace).ToListAsync());
            var page = await new PermissionAuditReader(db).ReadAsync(
                provisioned.OrganizationId, null, null, 50, default);
            Assert.Contains(page.Items, item => item.CorrelationId == trace &&
                item.ActionCode == AuthorizationAuditCodes.FeatureChanged);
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
