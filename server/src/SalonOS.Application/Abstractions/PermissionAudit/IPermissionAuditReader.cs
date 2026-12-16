namespace SalonOS.Application.Abstractions.PermissionAudit;

public sealed record PermissionAuditItem(
    Guid Id,
    DateTimeOffset OccurredAt,
    Guid ActorAccountId,
    Guid ActorMemberId,
    string ActionCode,
    string TargetType,
    string TargetId,
    string? BeforeState,
    string? AfterState,
    string CorrelationId);

public sealed record PermissionAuditPage(
    IReadOnlyList<PermissionAuditItem> Items,
    string? NextCursor);

public interface IPermissionAuditReader
{
    Task<PermissionAuditPage> ReadAsync(
        Guid organizationId,
        DateTimeOffset? beforeOccurredAt,
        Guid? beforeId,
        int pageSize,
        CancellationToken cancellationToken);
}
