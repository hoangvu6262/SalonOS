using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using SalonOS.Application.Abstractions.Roles;
using SalonOS.Application.Common;
using SalonOS.Domain.Authorization;
using SalonOS.Infrastructure.Persistence.Authorization;
using SalonOS.Infrastructure.Persistence.Entities.Authorization;

namespace SalonOS.Infrastructure.Persistence.Roles;

public sealed class RoleMutationStore(
    SalonOSDbContext db,
    AuthorizationMutationGuard guard,
    TimeProvider timeProvider) : IRoleMutationStore
{
    private const string DuplicateNameConstraint = "roles_organization_id_normalized_name_key";

    public async Task<RoleStoreResult> CreateAsync(
        CreateRoleStoreCommand command,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var actor = await guard.LockAndReadActorAsync(command.ActorAccountId,
                command.ActorMemberId, command.OrganizationId, cancellationToken);
            if (!AuthorizationMutationGuard.CanManageAccessAndGrant(actor, command.Permissions))
                return new(RoleStoreOutcome.ActorNotAuthorized, null);

            var role = new RoleEntity(command.OrganizationId, command.RoleId, command.Name,
                Normalize(command.Name), null, IsActive: true, Version: 1);
            db.Roles.Add(role);
            db.RolePermissions.AddRange(command.Permissions.Select(permission =>
                new RolePermissionEntity(command.OrganizationId, command.RoleId, permission)));
            db.PermissionAuditEvents.Add(Audit(command.OrganizationId, command.ActorAccountId,
                command.ActorMemberId, AuthorizationAuditCodes.RoleCreated,
                command.RoleId, null, RoleState(role, command.Permissions), command.CorrelationId));
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return new(RoleStoreOutcome.Success, View(role, command.Permissions));
        }
        catch (DbUpdateException error) when (error.InnerException is PostgresException
               { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: DuplicateNameConstraint })
        {
            await transaction.RollbackAsync(cancellationToken);
            return new(RoleStoreOutcome.DuplicateName, null);
        }
        catch (NpgsqlException error) when (error.IsTransient)
        {
            throw new DependencyUnavailableException("Role storage is unavailable.", error);
        }
    }

    public async Task<RoleStoreResult> UpdateAsync(
        UpdateRoleStoreCommand command,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var actor = await guard.LockAndReadActorAsync(command.ActorAccountId,
                command.ActorMemberId, command.OrganizationId, cancellationToken);
            if (!AuthorizationMutationGuard.CanManageAccessAndGrant(actor, command.Permissions))
                return new(RoleStoreOutcome.ActorNotAuthorized, null);

            var current = await db.Roles.AsNoTracking().SingleOrDefaultAsync(role =>
                role.OrganizationId == command.OrganizationId && role.Id == command.RoleId &&
                role.IsActive, cancellationToken);
            if (current is null)
                return new(RoleStoreOutcome.NotFound, null);
            if (current.Version != command.ExpectedVersion)
                return new(RoleStoreOutcome.StaleVersion, null);

            var currentPermissions = await db.RolePermissions.AsNoTracking()
                .Where(grant => grant.OrganizationId == command.OrganizationId &&
                                grant.RoleId == command.RoleId)
                .Select(grant => grant.PermissionCode)
                .ToListAsync(cancellationToken);
            if (currentPermissions.Contains(PermissionCodes.AdministrationManageAccess) &&
                !command.Permissions.Contains(PermissionCodes.AdministrationManageAccess) &&
                !await HasAdministratorOutsideRoleAsync(command.OrganizationId, command.RoleId, cancellationToken))
                return new(RoleStoreOutcome.LastAdministrator, null);

            var changed = await db.Roles.Where(role => role.OrganizationId == command.OrganizationId &&
                    role.Id == command.RoleId && role.Version == command.ExpectedVersion)
                .ExecuteUpdateAsync(update => update
                    .SetProperty(role => role.Name, command.Name)
                    .SetProperty(role => role.NormalizedName, Normalize(command.Name))
                    .SetProperty(role => role.Version, role => role.Version + 1), cancellationToken);
            if (changed == 0)
                return new(RoleStoreOutcome.StaleVersion, null);

            await db.RolePermissions.Where(grant => grant.OrganizationId == command.OrganizationId &&
                    grant.RoleId == command.RoleId)
                .ExecuteDeleteAsync(cancellationToken);
            db.RolePermissions.AddRange(command.Permissions.Select(permission =>
                new RolePermissionEntity(command.OrganizationId, command.RoleId, permission)));
            var updated = current with
            {
                Name = command.Name,
                NormalizedName = Normalize(command.Name),
                Version = current.Version + 1
            };
            db.PermissionAuditEvents.Add(Audit(command.OrganizationId, command.ActorAccountId,
                command.ActorMemberId, AuthorizationAuditCodes.RoleUpdated, command.RoleId,
                RoleState(current, currentPermissions), RoleState(updated, command.Permissions),
                command.CorrelationId));
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return new(RoleStoreOutcome.Success, View(updated, command.Permissions));
        }
        catch (PostgresException error) when (error.SqlState == PostgresErrorCodes.UniqueViolation &&
                                               error.ConstraintName == DuplicateNameConstraint)
        {
            await transaction.RollbackAsync(cancellationToken);
            return new(RoleStoreOutcome.DuplicateName, null);
        }
        catch (NpgsqlException error) when (error.IsTransient)
        {
            throw new DependencyUnavailableException("Role storage is unavailable.", error);
        }
    }

    public async Task<RoleStoreResult> DisableAsync(
        DisableRoleStoreCommand command,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var actor = await guard.LockAndReadActorAsync(command.ActorAccountId,
            command.ActorMemberId, command.OrganizationId, cancellationToken);
        if (!AuthorizationMutationGuard.CanManageAccessAndGrant(actor, []))
            return new(RoleStoreOutcome.ActorNotAuthorized, null);

        var current = await db.Roles.AsNoTracking().SingleOrDefaultAsync(role =>
            role.OrganizationId == command.OrganizationId && role.Id == command.RoleId && role.IsActive,
            cancellationToken);
        if (current is null)
            return new(RoleStoreOutcome.NotFound, null);
        if (current.Version != command.ExpectedVersion)
            return new(RoleStoreOutcome.StaleVersion, null);
        if (await db.RoleAssignments.AnyAsync(assignment =>
                assignment.OrganizationId == command.OrganizationId &&
                assignment.RoleId == command.RoleId, cancellationToken))
            return new(RoleStoreOutcome.AssignedRole, null);

        await db.Roles.Where(role => role.OrganizationId == command.OrganizationId &&
                role.Id == command.RoleId && role.Version == command.ExpectedVersion)
            .ExecuteUpdateAsync(update => update
                .SetProperty(role => role.IsActive, false)
                .SetProperty(role => role.Version, role => role.Version + 1), cancellationToken);
        var permissions = await db.RolePermissions.AsNoTracking()
            .Where(grant => grant.OrganizationId == command.OrganizationId && grant.RoleId == command.RoleId)
            .Select(grant => grant.PermissionCode).ToListAsync(cancellationToken);
        var updated = current with { IsActive = false, Version = current.Version + 1 };
        db.PermissionAuditEvents.Add(Audit(command.OrganizationId, command.ActorAccountId,
            command.ActorMemberId, AuthorizationAuditCodes.RoleDisabled, command.RoleId,
            RoleState(current, permissions), RoleState(updated, permissions), command.CorrelationId));
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new(RoleStoreOutcome.Success, View(updated, permissions));
    }

    private async Task<bool> HasAdministratorOutsideRoleAsync(
        Guid organizationId,
        Guid roleId,
        CancellationToken cancellationToken) => await (
        from assignment in db.RoleAssignments.AsNoTracking()
        join role in db.Roles.AsNoTracking()
            on new { assignment.OrganizationId, assignment.RoleId }
            equals new { role.OrganizationId, RoleId = role.Id }
        join grant in db.RolePermissions.AsNoTracking()
            on new { assignment.OrganizationId, assignment.RoleId }
            equals new { grant.OrganizationId, grant.RoleId }
        join member in db.OrganizationMembers.AsNoTracking()
            on new { assignment.OrganizationId, assignment.MemberId }
            equals new { member.OrganizationId, MemberId = member.Id }
        where assignment.OrganizationId == organizationId && assignment.BranchId == null &&
              assignment.RoleId != roleId && role.IsActive && member.IsActive &&
              grant.PermissionCode == PermissionCodes.AdministrationManageAccess
        select assignment.MemberId).AnyAsync(cancellationToken);

    private static string Normalize(string name) => name.Trim().ToLowerInvariant();

    private static RoleView View(RoleEntity role, IEnumerable<string> permissions) => new(
        role.Id, role.Name, role.TemplateCode, role.IsActive, role.Version,
        permissions.Order(StringComparer.Ordinal).ToArray());

    private static object RoleState(RoleEntity role, IEnumerable<string> permissions) => new
    {
        role.Id,
        role.Name,
        role.TemplateCode,
        role.IsActive,
        role.Version,
        Permissions = permissions.Order(StringComparer.Ordinal).ToArray()
    };

    private PermissionAuditEventEntity Audit(
        Guid organizationId,
        Guid actorAccountId,
        Guid actorMemberId,
        string actionCode,
        Guid targetId,
        object? before,
        object? after,
        string correlationId) => new(
        Guid.NewGuid(), organizationId, timeProvider.GetUtcNow(), actorAccountId, actorMemberId,
        actionCode, AuthorizationAuditCodes.RoleTarget, targetId.ToString(),
        before is null ? null : JsonSerializer.SerializeToDocument(before),
        after is null ? null : JsonSerializer.SerializeToDocument(after), correlationId);
}
