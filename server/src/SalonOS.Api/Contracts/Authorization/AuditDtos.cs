using SalonOS.Application.Abstractions.PermissionAudit;

namespace SalonOS.Api.Contracts.Authorization;

public sealed record PermissionAuditResponseDto(
    Guid Id,
    DateTimeOffset OccurredAt,
    Guid ActorAccountId,
    Guid ActorMemberId,
    string ActionCode,
    string TargetType,
    string TargetId,
    string? BeforeState,
    string? AfterState,
    string CorrelationId)
{
    public static PermissionAuditResponseDto From(PermissionAuditItem item) => new(
        item.Id, item.OccurredAt, item.ActorAccountId, item.ActorMemberId,
        item.ActionCode, item.TargetType, item.TargetId, item.BeforeState,
        item.AfterState, item.CorrelationId);
}
