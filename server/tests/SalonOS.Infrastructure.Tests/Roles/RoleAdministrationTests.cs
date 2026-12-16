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
        await using var transaction = await db.Database.BeginTransactionAsync();
        var provisioned = await new ProvisionOrganizationHandler(new OrganizationProvisioningStore(db))
            .HandleAsync(new(Guid.NewGuid(), "Role Salon", "Main", "UTC",
                $"{Guid.NewGuid():N}@example.com"), default);
        var trace = Guid.NewGuid().ToString("N");
        var roleId = Guid.NewGuid();
        var store = new RoleMutationStore(db, new AuthorizationMutationGuard(db), TimeProvider.System);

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
}
