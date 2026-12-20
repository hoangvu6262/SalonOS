using Microsoft.EntityFrameworkCore;
using SalonOS.Application.Organizations.ProvisionOrganization;
using SalonOS.Domain.Authorization;
using SalonOS.Infrastructure.Persistence;
using SalonOS.Infrastructure.Persistence.Authorization;
using SalonOS.Infrastructure.Persistence.Organizations;
using Xunit;

namespace SalonOS.Infrastructure.Tests.Authorization;

public sealed class AccessSnapshotTests
{
    private static SalonOSDbContext OpenContext() => new(
        new DbContextOptionsBuilder<SalonOSDbContext>()
            .UseNpgsql(PostgresFactAttribute.ConnectionString).Options);

    [PostgresFact]
    public async Task ProvisionedAdministratorHasCurrentCeoAccess()
    {
        await using var db = OpenContext();
        await using var transaction = await db.Database.BeginTransactionAsync();
        var organizationId = Guid.NewGuid();
        var result = await new ProvisionOrganizationHandler(new OrganizationProvisioningStore(db))
            .HandleAsync(new(organizationId, "Access Salon", "Main", "UTC",
                $"{Guid.NewGuid():N}@example.com"), default);
        db.ChangeTracker.Clear();

        var snapshot = await new AccessSnapshotReader(db, TimeProvider.System).ReadAsync(
            result.AccountId, organizationId, result.BranchId, default);

        Assert.NotNull(snapshot);
        Assert.Contains(PermissionCodes.AdministrationManageAccess, snapshot.Permissions);
        Assert.Equal(FeatureCodes.AllToggleable.Order(), snapshot.EnabledFeatures
            .Where(code => code != FeatureCodes.Administration).Order());
    }
}
