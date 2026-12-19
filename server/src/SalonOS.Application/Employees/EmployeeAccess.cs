using SalonOS.Application.Authorization;
using SalonOS.Application.Common;
using SalonOS.Domain.Authorization;

namespace SalonOS.Application.Employees;

public sealed class EmployeeAccess(IAccessEvaluator evaluator)
{
    public Task<OperationResult<AccessSnapshot>> DirectoryAsync(Guid accountId, Guid organizationId,
        Guid? branchId, CancellationToken ct) => Evaluate(accountId, organizationId, branchId,
            FeatureCodes.Employees, PermissionCodes.EmployeesView, ct);
    public Task<OperationResult<AccessSnapshot>> CreateAsync(Guid accountId, Guid organizationId,
        CancellationToken ct) => Evaluate(accountId, organizationId, null,
            FeatureCodes.Employees, PermissionCodes.EmployeesAdd, ct);
    public Task<OperationResult<AccessSnapshot>> EditAsync(Guid accountId, Guid organizationId,
        CancellationToken ct) => Evaluate(accountId, organizationId, null,
            FeatureCodes.Employees, PermissionCodes.EmployeesEdit, ct);
    public Task<OperationResult<AccessSnapshot>> ViewCompensationAsync(Guid accountId, Guid organizationId,
        CancellationToken ct) => EvaluateCompensation(accountId, organizationId,
            PermissionCodes.EmployeesViewCompensation, ct);
    public Task<OperationResult<AccessSnapshot>> EditCompensationAsync(Guid accountId, Guid organizationId,
        CancellationToken ct) => EvaluateCompensation(accountId, organizationId,
            PermissionCodes.EmployeesEditCompensation, ct);

    private async Task<OperationResult<AccessSnapshot>> EvaluateCompensation(Guid accountId,
        Guid organizationId, string permission, CancellationToken ct)
    {
        var result = await Evaluate(accountId, organizationId, null, FeatureCodes.Employees, permission, ct);
        return result.IsSuccess && !result.Value!.EnabledFeatures.Contains(FeatureCodes.Payroll)
            ? OperationResult<AccessSnapshot>.Failure(AuthorizationErrors.FeatureDisabled)
            : result;
    }

    private Task<OperationResult<AccessSnapshot>> Evaluate(Guid accountId, Guid organizationId, Guid? branchId,
        string feature, string permission, CancellationToken ct) => evaluator.EvaluateAsync(new(
            accountId, organizationId, branchId, feature, permission, ResourceScopeRequirement.Assignment), ct);
}
