using Microsoft.EntityFrameworkCore;
using Npgsql;
using SalonOS.Application.Organizations.ProvisionOrganization;
using SalonOS.Domain.Organizations;
using SalonOS.Domain.Authorization;
using SalonOS.Infrastructure.Persistence.Entities.Authorization;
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
            organizationId, memberId, accountId.Value, IsActive: true));
        db.BranchMembers.Add(new BranchMemberEntity(organizationId, branchId, memberId));

        var roleIds = DefaultRoleTemplates.All.ToDictionary(
            template => template.Code,
            _ => Guid.NewGuid(),
            StringComparer.Ordinal);
        foreach (var template in DefaultRoleTemplates.All)
        {
            var roleId = roleIds[template.Code];
            db.Roles.Add(new RoleEntity(
                organizationId,
                roleId,
                template.DisplayName,
                template.DisplayName.ToLowerInvariant(),
                template.Code,
                IsActive: true,
                Version: 1));
            db.RolePermissions.AddRange(template.Permissions.Select(permission =>
                new RolePermissionEntity(organizationId, roleId, permission)));
        }

        db.OrganizationFeatures.AddRange(FeatureCodes.AllToggleable.Select(feature =>
            new OrganizationFeatureEntity(organizationId, feature, IsEnabled: true, Version: 1)));
        db.RoleAssignments.Add(new RoleAssignmentEntity(
            organizationId,
            Guid.NewGuid(),
            memberId,
            roleIds[RoleTemplateCodes.Ceo],
            BranchId: null,
            Version: 1));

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
