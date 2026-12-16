using Microsoft.EntityFrameworkCore;
using Npgsql;
using SalonOS.Application.Organizations.ProvisionOrganization;
using SalonOS.Domain.Organizations;
using SalonOS.Infrastructure.Persistence.Entities.Organizations;

namespace SalonOS.Infrastructure.Persistence.Organizations;

public sealed class OrganizationProvisioningStore(SalonOSDbContext db) : IOrganizationProvisioningStore
{
    private const string OrganizationPrimaryKey = "organizations_pkey";

    public async Task<ProvisionOrganizationResult> CreateAsync(
        OrganizationRegistration registration, CancellationToken cancellationToken)
    {
        var organizationId = registration.OrganizationId;
        var accountId = await db.Accounts
            .Where(x => x.Email == registration.AdministratorEmail)
            .Select(x => (Guid?)x.Id)
            .SingleOrDefaultAsync(cancellationToken);

        if (accountId is null)
        {
            accountId = Guid.NewGuid();
            db.Accounts.Add(new AccountEntity(accountId.Value, registration.AdministratorEmail));
        }

        var branchId = Guid.NewGuid();
        var memberId = Guid.NewGuid();
        db.Organizations.Add(new OrganizationEntity(organizationId, registration.Name));
        db.Branches.Add(new BranchEntity(organizationId, branchId, registration.BranchName, registration.TimeZone));
        db.OrganizationMembers.Add(new OrganizationMemberEntity(
            organizationId, memberId, accountId.Value, IsActive: true, IsInitialAdministrator: true));
        db.BranchMembers.Add(new BranchMemberEntity(organizationId, branchId, memberId));

        try
        {
            // One save makes account creation and all tenant-scoped inserts atomic.
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException error) when (error.InnerException is PostgresException
               { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: OrganizationPrimaryKey })
        {
            throw new OrganizationAlreadyExistsException(organizationId);
        }

        return new ProvisionOrganizationResult(organizationId, branchId, accountId.Value, memberId);
    }
}
