using SalonOS.Application.Authorization;
using SalonOS.Application.Common;
using SalonOS.Domain.Authorization;

namespace SalonOS.Application.PayrollCodes;

public sealed class PayrollCodeAccess(IAccessEvaluator evaluator)
{
    public Task<OperationResult<AccessSnapshot>> EvaluateAsync(Guid accountId, Guid organizationId, CancellationToken ct) =>
        evaluator.EvaluateAsync(new(
            accountId, organizationId, null, FeatureCodes.Payroll, PermissionCodes.PayrollManageCodes,
            ResourceScopeRequirement.Assignment), ct);
}
