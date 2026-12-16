using SalonOS.Application.Abstractions.Features;
using SalonOS.Application.Authorization;
using SalonOS.Application.Common;
using SalonOS.Domain.Authorization;

namespace SalonOS.Application.Features.SetFeatureState;

public sealed record SetFeatureStateCommand(
    Guid ActorAccountId,
    Guid OrganizationId,
    string FeatureCode,
    bool IsEnabled,
    long ExpectedVersion,
    string CorrelationId);

public sealed class SetFeatureStateHandler(IAccessEvaluator access, IFeatureStore features)
{
    public async Task<OperationResult<FeatureView>> HandleAsync(
        SetFeatureStateCommand command,
        CancellationToken cancellationToken)
    {
        var authorized = await access.EvaluateAsync(new(
            command.ActorAccountId, command.OrganizationId, null, FeatureCodes.Administration,
            PermissionCodes.AdministrationManageFeatures, ResourceScopeRequirement.Assignment),
            cancellationToken);
        if (!authorized.IsSuccess)
            return OperationResult<FeatureView>.Failure(authorized.Error!);
        if (!FeatureCodes.All.Contains(command.FeatureCode))
            return OperationResult<FeatureView>.Failure(new(
                "features.unknown", "The feature code is unknown.", ErrorKind.Validation));

        var stored = await features.SetAsync(new(
            command.ActorAccountId, authorized.Value!.MemberId, command.OrganizationId,
            command.FeatureCode, command.IsEnabled, command.ExpectedVersion,
            command.CorrelationId), cancellationToken);
        return stored.Outcome == FeatureStoreOutcome.Success
            ? OperationResult<FeatureView>.Success(stored.Feature!)
            : OperationResult<FeatureView>.Failure(FeatureErrors.From(stored.Outcome));
    }
}
