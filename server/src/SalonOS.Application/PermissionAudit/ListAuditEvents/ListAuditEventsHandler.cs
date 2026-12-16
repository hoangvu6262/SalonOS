using SalonOS.Application.Abstractions.PermissionAudit;
using SalonOS.Application.Authorization;
using SalonOS.Application.Common;
using SalonOS.Domain.Authorization;

namespace SalonOS.Application.PermissionAudit.ListAuditEvents;

public sealed class ListAuditEventsHandler(IAccessEvaluator access, IPermissionAuditReader audit)
{
    public const int DefaultPageSize = 50;
    public const int MaximumPageSize = 100;

    public async Task<OperationResult<PermissionAuditPage>> HandleAsync(
        Guid actorAccountId,
        Guid organizationId,
        string? cursorValue,
        int? requestedPageSize,
        CancellationToken cancellationToken)
    {
        var authorized = await access.EvaluateAsync(new(
            actorAccountId, organizationId, null, FeatureCodes.Administration,
            PermissionCodes.AdministrationViewAudit, ResourceScopeRequirement.Assignment),
            cancellationToken);
        if (!authorized.IsSuccess)
            return OperationResult<PermissionAuditPage>.Failure(authorized.Error!);
        if (!AuditCursor.TryParse(cursorValue, out var cursor))
            return OperationResult<PermissionAuditPage>.Failure(new(
                "audit.invalid_cursor", "The audit cursor is invalid.", ErrorKind.Validation));

        var pageSize = requestedPageSize ?? DefaultPageSize;
        if (pageSize < 1 || pageSize > MaximumPageSize)
            return OperationResult<PermissionAuditPage>.Failure(new(
                "audit.invalid_page_size", "The audit page size is invalid.", ErrorKind.Validation));
        return OperationResult<PermissionAuditPage>.Success(await audit.ReadAsync(
            organizationId, cursor?.OccurredAt, cursor?.Id, pageSize, cancellationToken));
    }
}
