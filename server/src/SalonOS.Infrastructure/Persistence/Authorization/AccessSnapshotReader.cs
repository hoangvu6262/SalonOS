using Microsoft.EntityFrameworkCore;
using SalonOS.Application.Abstractions.Authorization;
using SalonOS.Application.Authorization;
using SalonOS.Domain.Authorization;

namespace SalonOS.Infrastructure.Persistence.Authorization;

public sealed class AccessSnapshotReader(SalonOSDbContext db, TimeProvider clock) : IAccessSnapshotReader
{
    public async Task<AccessSnapshot?> ReadAsync(
        Guid accountId,
        Guid organizationId,
        Guid? branchId,
        CancellationToken cancellationToken)
    {
        var memberId = await db.OrganizationMembers.AsNoTracking()
            .Where(member => member.OrganizationId == organizationId &&
                             member.AccountId == accountId && member.IsActive)
            .Select(member => (Guid?)member.Id)
            .SingleOrDefaultAsync(cancellationToken);
        if (memberId is null)
            return null;

        if (branchId is not null)
        {
            var effectiveOn = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
            var isDirectoryMember = await db.BranchMembers.AsNoTracking().AnyAsync(link =>
                link.OrganizationId == organizationId && link.BranchId == branchId &&
                link.MemberId == memberId, cancellationToken);
            var isAssignedEmployee = isDirectoryMember || await (
                from employee in db.Employees.AsNoTracking()
                join assignment in db.EmployeeBranchAssignments.AsNoTracking()
                    on new { employee.OrganizationId, EmployeeId = employee.Id }
                    equals new { assignment.OrganizationId, assignment.EmployeeId }
                where employee.OrganizationId == organizationId && employee.MemberId == memberId &&
                      assignment.BranchId == branchId && assignment.EffectiveFrom <= effectiveOn &&
                      (assignment.EffectiveTo == null || assignment.EffectiveTo >= effectiveOn)
                select assignment.Id).AnyAsync(cancellationToken);
            if (!isAssignedEmployee)
                return null;
        }

        var assignments = await (
            from assignment in db.RoleAssignments.AsNoTracking()
            join role in db.Roles.AsNoTracking()
                on new { assignment.OrganizationId, assignment.RoleId }
                equals new { role.OrganizationId, RoleId = role.Id }
            where assignment.OrganizationId == organizationId &&
                  assignment.MemberId == memberId && role.IsActive &&
                  (assignment.BranchId == null || assignment.BranchId == branchId)
            select new AccessRoleSource(role.Id, role.Name, assignment.BranchId, assignment.Version))
            .ToListAsync(cancellationToken);

        var roleIds = assignments.Select(source => source.RoleId).ToArray();
        var permissions = await db.RolePermissions.AsNoTracking()
            .Where(grant => grant.OrganizationId == organizationId && roleIds.Contains(grant.RoleId))
            .Select(grant => grant.PermissionCode)
            .Distinct()
            .ToListAsync(cancellationToken);
        var features = await db.OrganizationFeatures.AsNoTracking()
            .Where(feature => feature.OrganizationId == organizationId && feature.IsEnabled)
            .Select(feature => feature.FeatureCode)
            .ToListAsync(cancellationToken);
        features.Add(FeatureCodes.Administration);

        return new AccessSnapshot(
            accountId,
            organizationId,
            memberId.Value,
            branchId,
            features.ToHashSet(StringComparer.Ordinal),
            permissions.ToHashSet(StringComparer.Ordinal),
            assignments);
    }
}
