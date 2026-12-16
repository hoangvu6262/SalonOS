namespace SalonOS.Application.Abstractions.Features;

public sealed record FeatureView(
    string Code,
    string DisplayKey,
    bool IsToggleable,
    bool IsEnabled,
    long Version);

public enum FeatureStoreOutcome
{
    Success,
    NotFound,
    NotToggleable,
    StaleVersion,
    ActorNotAuthorized
}

public sealed record FeatureStoreResult(FeatureStoreOutcome Outcome, FeatureView? Feature);

public sealed record SetFeatureStoreCommand(
    Guid ActorAccountId,
    Guid ActorMemberId,
    Guid OrganizationId,
    string FeatureCode,
    bool IsEnabled,
    long ExpectedVersion,
    string CorrelationId);

public interface IFeatureStore
{
    Task<IReadOnlyList<FeatureView>> ListAsync(Guid organizationId, CancellationToken cancellationToken);
    Task<FeatureStoreResult> SetAsync(SetFeatureStoreCommand command, CancellationToken cancellationToken);
}
