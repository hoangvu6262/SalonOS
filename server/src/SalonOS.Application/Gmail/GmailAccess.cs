using SalonOS.Application.Authorization;
using SalonOS.Application.Common;
using SalonOS.Domain.Authorization;

namespace SalonOS.Application.Gmail;

public sealed record InboxScope(Guid OrganizationId, Guid? BranchId);

public sealed class GmailAccess(IAccessEvaluator evaluator)
{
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
