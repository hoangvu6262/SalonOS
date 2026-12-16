using System.Text.Json;

namespace SalonOS.Infrastructure.Persistence.Entities.Authorization;

public sealed record FeatureEntity(string Code, string DisplayKey, bool IsToggleable);

public sealed record PermissionEntity(string Code, string FeatureCode, string DisplayKey);

public sealed record OrganizationFeatureEntity(
    Guid OrganizationId, string FeatureCode, bool IsEnabled, long Version);

public sealed record RoleEntity(
    Guid OrganizationId,
    Guid Id,
    string Name,
    string NormalizedName,
    string? TemplateCode,
    bool IsActive,
    long Version);

public sealed record RolePermissionEntity(Guid OrganizationId, Guid RoleId, string PermissionCode);

public sealed record RoleAssignmentEntity(
    Guid OrganizationId,
    Guid Id,
    Guid MemberId,
    Guid RoleId,
    Guid? BranchId,
    long Version);

public sealed record PermissionAuditEventEntity(
    Guid Id,
    Guid OrganizationId,
    DateTimeOffset OccurredAt,
    Guid ActorAccountId,
    Guid ActorMemberId,
    string ActionCode,
    string TargetType,
    string TargetId,
    JsonDocument? BeforeState,
    JsonDocument? AfterState,
    string CorrelationId);
