using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using SalonOS.Application.Abstractions.RoleAssignments;
using SalonOS.Application.Common;
using SalonOS.Domain.Authorization;
using SalonOS.Infrastructure.Persistence.Authorization;
using SalonOS.Infrastructure.Persistence.Entities.Authorization;

namespace SalonOS.Infrastructure.Persistence.RoleAssignments;

public sealed class RoleAssignmentStore(
    SalonOSDbContext db,
    AuthorizationMutationGuard guard,
    TimeProvider timeProvider) : IRoleAssignmentStore
{
    public async Task<IReadOnlyList<RoleAssignmentView>> ListAsync(
        Guid organizationId,
        CancellationToken cancellationToken) =>
        await db.RoleAssignments.AsNoTracking()
            .Where(assignment => assignment.OrganizationId == organizationId)
            .OrderBy(assignment => assignment.MemberId)
            .ThenBy(assignment => assignment.BranchId)
            .Select(assignment => new RoleAssignmentView(
                assignment.Id, assignment.MemberId, assignment.RoleId,
                assignment.BranchId, assignment.Version))
            .ToListAsync(cancellationToken);

    public async Task<RoleAssignmentStoreResult> AssignAsync(
        AssignRoleStoreCommand command,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var actor = await guard.LockAndReadActorAsync(command.ActorAccountId,
                command.ActorMemberId, command.OrganizationId, cancellationToken);
            var role = await db.Roles.AsNoTracking().SingleOrDefaultAsync(candidate =>
                candidate.OrganizationId == command.OrganizationId && candidate.Id == command.RoleId &&
                candidate.IsActive, cancellationToken);
            if (role is null)
                return new(RoleAssignmentStoreOutcome.InvalidTarget, null);

            var permissions = await db.RolePermissions.AsNoTracking()
                .Where(grant => grant.OrganizationId == command.OrganizationId &&
                                grant.RoleId == command.RoleId)
                .Select(grant => grant.PermissionCode)
                .ToListAsync(cancellationToken);
            if (!AuthorizationMutationGuard.CanManageAccessAndGrant(actor, permissions))
                return new(RoleAssignmentStoreOutcome.ActorNotAuthorized, null);

            var validMember = await db.OrganizationMembers.AsNoTracking().AnyAsync(member =>
                member.OrganizationId == command.OrganizationId && member.Id == command.MemberId &&
                member.IsActive, cancellationToken);
            var validBranchMember = command.BranchId is null ||
                await db.BranchMembers.AsNoTracking().AnyAsync(link =>
                    link.OrganizationId == command.OrganizationId && link.BranchId == command.BranchId &&
                    link.MemberId == command.MemberId, cancellationToken);
            if (!validMember || !validBranchMember)
                return new(RoleAssignmentStoreOutcome.InvalidTarget, null);

            var current = await db.RoleAssignments.AsNoTracking().SingleOrDefaultAsync(assignment =>
                assignment.OrganizationId == command.OrganizationId &&
                assignment.MemberId == command.MemberId && assignment.BranchId == command.BranchId,
                cancellationToken);
            if (current is null && command.ExpectedVersion is not null ||
                current is not null && command.ExpectedVersion != current.Version)
                return new(RoleAssignmentStoreOutcome.StaleVersion, null);

            RoleAssignmentEntity updated;
            if (current is null)
            {
                updated = new(command.OrganizationId, Guid.NewGuid(), command.MemberId,
                    command.RoleId, command.BranchId, Version: 1);
                db.RoleAssignments.Add(updated);
                await db.SaveChangesAsync(cancellationToken);
            }
            else
            {
                var changed = await db.RoleAssignments.Where(assignment =>
                        assignment.OrganizationId == command.OrganizationId && assignment.Id == current.Id &&
                        assignment.Version == command.ExpectedVersion)
                    .ExecuteUpdateAsync(update => update
                        .SetProperty(assignment => assignment.RoleId, command.RoleId)
                        .SetProperty(assignment => assignment.Version, assignment => assignment.Version + 1),
                        cancellationToken);
                if (changed == 0)
                    return new(RoleAssignmentStoreOutcome.StaleVersion, null);
                updated = current with { RoleId = command.RoleId, Version = current.Version + 1 };
            }

            if (!await HasAdministratorAsync(command.OrganizationId, cancellationToken))
                return new(RoleAssignmentStoreOutcome.LastAdministrator, null);

            db.PermissionAuditEvents.Add(Audit(command.OrganizationId, command.ActorAccountId,
                command.ActorMemberId, AuthorizationAuditCodes.AssignmentChanged, updated.Id,
                current is null ? null : State(current), State(updated), command.CorrelationId));
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return new(RoleAssignmentStoreOutcome.Success, View(updated));
        }
        catch (NpgsqlException error) when (error.IsTransient)
        {
            throw new DependencyUnavailableException("Role assignment storage is unavailable.", error);
        }
    }

    public async Task<RoleAssignmentStoreResult> RemoveAsync(
        RemoveAssignmentStoreCommand command,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var actor = await guard.LockAndReadActorAsync(command.ActorAccountId,
                command.ActorMemberId, command.OrganizationId, cancellationToken);
            if (!AuthorizationMutationGuard.CanManageAccessAndGrant(actor, []))
                return new(RoleAssignmentStoreOutcome.ActorNotAuthorized, null);

            var current = await db.RoleAssignments.AsNoTracking().SingleOrDefaultAsync(assignment =>
                assignment.OrganizationId == command.OrganizationId && assignment.Id == command.AssignmentId,
                cancellationToken);
            if (current is null)
                return new(RoleAssignmentStoreOutcome.NotFound, null);
            if (current.Version != command.ExpectedVersion)
                return new(RoleAssignmentStoreOutcome.StaleVersion, null);

            var removed = await db.RoleAssignments.Where(assignment =>
                    assignment.OrganizationId == command.OrganizationId && assignment.Id == command.AssignmentId &&
                    assignment.Version == command.ExpectedVersion)
                .ExecuteDeleteAsync(cancellationToken);
            if (removed == 0)
                return new(RoleAssignmentStoreOutcome.StaleVersion, null);
            if (!await HasAdministratorAsync(command.OrganizationId, cancellationToken))
                return new(RoleAssignmentStoreOutcome.LastAdministrator, null);

            db.PermissionAuditEvents.Add(Audit(command.OrganizationId, command.ActorAccountId,
                command.ActorMemberId, AuthorizationAuditCodes.AssignmentRemoved, current.Id,
                State(current), null, command.CorrelationId));
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return new(RoleAssignmentStoreOutcome.Success, View(current));
        }
        catch (NpgsqlException error) when (error.IsTransient)
        {
            throw new DependencyUnavailableException("Role assignment storage is unavailable.", error);
        }
    }

    private async Task<bool> HasAdministratorAsync(
        Guid organizationId,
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
              role.IsActive && member.IsActive &&
              grant.PermissionCode == PermissionCodes.AdministrationManageAccess
        select assignment.MemberId).AnyAsync(cancellationToken);

    private static RoleAssignmentView View(RoleAssignmentEntity assignment) => new(
        assignment.Id, assignment.MemberId, assignment.RoleId, assignment.BranchId, assignment.Version);

    private static object State(RoleAssignmentEntity assignment) => new
    {
        assignment.Id,
        assignment.MemberId,
        assignment.RoleId,
        assignment.BranchId,
        assignment.Version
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
        actionCode, AuthorizationAuditCodes.AssignmentTarget, targetId.ToString(),
        before is null ? null : JsonSerializer.SerializeToDocument(before),
        after is null ? null : JsonSerializer.SerializeToDocument(after), correlationId);
}
