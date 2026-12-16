using Microsoft.EntityFrameworkCore;
using SalonOS.Domain.Authorization;

namespace SalonOS.Infrastructure.Persistence.Authorization;

public sealed record MutationActor(Guid MemberId, IReadOnlySet<string> Permissions);

public sealed class AuthorizationMutationGuard(SalonOSDbContext db)
{
    public async Task<MutationActor?> LockAndReadActorAsync(
        Guid accountId,
        Guid memberId,
        Guid organizationId,
        CancellationToken cancellationToken)
    {
        await db.Organizations
            .FromSqlInterpolated($"SELECT id, name FROM public.organizations WHERE id = {organizationId} FOR UPDATE")
            .SingleOrDefaultAsync(cancellationToken);

        var active = await db.OrganizationMembers.AsNoTracking().AnyAsync(member =>
            member.OrganizationId == organizationId && member.Id == memberId &&
            member.AccountId == accountId && member.IsActive, cancellationToken);
        if (!active)
            return null;

        var permissions = await (
            from assignment in db.RoleAssignments.AsNoTracking()
            join role in db.Roles.AsNoTracking()
                on new { assignment.OrganizationId, assignment.RoleId }
                equals new { role.OrganizationId, RoleId = role.Id }
            join grant in db.RolePermissions.AsNoTracking()
                on new { assignment.OrganizationId, assignment.RoleId }
                equals new { grant.OrganizationId, grant.RoleId }
            where assignment.OrganizationId == organizationId && assignment.MemberId == memberId &&
                  assignment.BranchId == null && role.IsActive
            select grant.PermissionCode)
            .Distinct()
            .ToListAsync(cancellationToken);
        return new(memberId, permissions.ToHashSet(StringComparer.Ordinal));
    }

    public static bool CanManageAccessAndGrant(MutationActor? actor, IEnumerable<string> permissions) =>
        actor is not null &&
        actor.Permissions.Contains(PermissionCodes.AdministrationManageAccess) &&
        permissions.All(actor.Permissions.Contains);

    public static bool HasPermission(MutationActor? actor, string permission) =>
        actor is not null && actor.Permissions.Contains(permission);
}
