using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using SalonOS.Application.Abstractions.Features;
using SalonOS.Application.Common;
using SalonOS.Domain.Authorization;
using SalonOS.Infrastructure.Persistence.Authorization;
using SalonOS.Infrastructure.Persistence.Entities.Authorization;

namespace SalonOS.Infrastructure.Persistence.Features;

public sealed class FeatureStore(
    SalonOSDbContext db,
    AuthorizationMutationGuard guard,
    TimeProvider timeProvider) : IFeatureStore
{
    public async Task<IReadOnlyList<FeatureView>> ListAsync(
        Guid organizationId,
        CancellationToken cancellationToken)
    {
        var definitions = await db.Features.AsNoTracking().OrderBy(feature => feature.Code)
            .ToListAsync(cancellationToken);
        var settings = await db.OrganizationFeatures.AsNoTracking()
            .Where(feature => feature.OrganizationId == organizationId)
            .ToDictionaryAsync(feature => feature.FeatureCode, StringComparer.Ordinal, cancellationToken);
        return definitions.Select(definition => settings.TryGetValue(definition.Code, out var setting)
            ? new FeatureView(definition.Code, definition.DisplayKey, definition.IsToggleable,
                setting.IsEnabled, setting.Version)
            : new FeatureView(definition.Code, definition.DisplayKey, definition.IsToggleable,
                IsEnabled: !definition.IsToggleable, Version: 1)).ToArray();
    }

    public async Task<FeatureStoreResult> SetAsync(
        SetFeatureStoreCommand command,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var actor = await guard.LockAndReadActorAsync(command.ActorAccountId,
                command.ActorMemberId, command.OrganizationId, cancellationToken);
            if (!AuthorizationMutationGuard.HasPermission(actor, PermissionCodes.AdministrationManageFeatures))
                return new(FeatureStoreOutcome.ActorNotAuthorized, null);

            var definition = await db.Features.AsNoTracking().SingleOrDefaultAsync(feature =>
                feature.Code == command.FeatureCode, cancellationToken);
            if (definition is null)
                return new(FeatureStoreOutcome.NotFound, null);
            if (!definition.IsToggleable)
                return new(FeatureStoreOutcome.NotToggleable, null);

            var current = await db.OrganizationFeatures.AsNoTracking().SingleOrDefaultAsync(feature =>
                feature.OrganizationId == command.OrganizationId &&
                feature.FeatureCode == command.FeatureCode, cancellationToken);
            if (current is null)
                return new(FeatureStoreOutcome.NotFound, null);
            if (current.Version != command.ExpectedVersion)
                return new(FeatureStoreOutcome.StaleVersion, null);

            var changed = await db.OrganizationFeatures.Where(feature =>
                    feature.OrganizationId == command.OrganizationId &&
                    feature.FeatureCode == command.FeatureCode &&
                    feature.Version == command.ExpectedVersion)
                .ExecuteUpdateAsync(update => update
                    .SetProperty(feature => feature.IsEnabled, command.IsEnabled)
                    .SetProperty(feature => feature.Version, feature => feature.Version + 1),
                    cancellationToken);
            if (changed == 0)
                return new(FeatureStoreOutcome.StaleVersion, null);

            var updated = current with { IsEnabled = command.IsEnabled, Version = current.Version + 1 };
            db.PermissionAuditEvents.Add(new(
                Guid.NewGuid(), command.OrganizationId, timeProvider.GetUtcNow(),
                command.ActorAccountId, command.ActorMemberId,
                AuthorizationAuditCodes.FeatureChanged, AuthorizationAuditCodes.FeatureTarget,
                command.FeatureCode,
                JsonSerializer.SerializeToDocument(State(current)),
                JsonSerializer.SerializeToDocument(State(updated)),
                command.CorrelationId));
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return new(FeatureStoreOutcome.Success, new(
                definition.Code, definition.DisplayKey, definition.IsToggleable,
                updated.IsEnabled, updated.Version));
        }
        catch (NpgsqlException error) when (error.IsTransient)
        {
            throw new DependencyUnavailableException("Feature storage is unavailable.", error);
        }
    }

    private static object State(OrganizationFeatureEntity feature) => new
    {
        feature.FeatureCode,
        feature.IsEnabled,
        feature.Version
    };
}
