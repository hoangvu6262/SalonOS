using SalonOS.Application.Authorization;
using SalonOS.Application.Common;
using SalonOS.Domain.Authorization;

namespace SalonOS.Application.Gmail;

public sealed record InboxScope(Guid OrganizationId, Guid? BranchId);

public sealed record GmailLookupScope(InboxScope Inbox, bool Sources, bool Employees, bool Services = false);

public sealed class GmailAccess(IAccessEvaluator evaluator)
{
    public Task<OperationResult<GmailLookupScope>> BookingsAsync(Guid account, InboxScope scope, CancellationToken ct) =>
        LookupAsync(account, scope, PermissionCodes.GmailViewBookings, ct);

    public Task<OperationResult<GmailLookupScope>> RoutingAsync(Guid account, InboxScope scope, CancellationToken ct) =>
        LookupAsync(account, scope, PermissionCodes.GmailManageRouting, ct);

    private async Task<OperationResult<GmailLookupScope>> LookupAsync(Guid account, InboxScope scope, string permission,
        CancellationToken ct)
    {
        var access = await evaluator.EvaluateAsync(new(account, scope.OrganizationId, scope.BranchId,
            FeatureCodes.Gmail, permission, ResourceScopeRequirement.Assignment), ct);
        return access.Map(x => new GmailLookupScope(scope,
            x.EnabledFeatures.Contains(FeatureCodes.Catalogs) &&
            (x.Permissions.Contains(PermissionCodes.CatalogsView) ||
             x.Permissions.Contains(PermissionCodes.CatalogsManage)),
            x.EnabledFeatures.Contains(FeatureCodes.Employees) &&
            x.Permissions.Contains(PermissionCodes.EmployeesView),
            x.EnabledFeatures.Contains(FeatureCodes.Services) &&
            x.Permissions.Contains(PermissionCodes.ServicesView)));
    }

    public async Task<ApplicationError?> CheckAsync(Guid accountId, InboxScope scope, CancellationToken ct)
    {
        var result = await evaluator.EvaluateAsync(new(accountId, scope.OrganizationId, scope.BranchId,
            FeatureCodes.Gmail, PermissionCodes.GmailConfigureConnections, ResourceScopeRequirement.Assignment), ct);
        return result.Error;
    }
}

public static class GmailErrors
{
    public static readonly ApplicationError Conflict = new("gmail.conflict", "Refresh the connection.", ErrorKind.Conflict);
    public static readonly ApplicationError Consent = new("gmail.consent", "Restart authorization.", ErrorKind.Validation);
    public static readonly ApplicationError Configuration = new("gmail.configuration", "Configure Google OAuth.", ErrorKind.Unavailable);
    public static readonly ApplicationError Invalid = new("gmail.invalid", "Check connection settings.", ErrorKind.Validation);
    public static readonly ApplicationError Remote = new("gmail.remote", "Google request failed.", ErrorKind.Unavailable);
}
