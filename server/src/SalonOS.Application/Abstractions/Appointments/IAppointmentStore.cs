using SalonOS.Application.Common;

namespace SalonOS.Application.Abstractions.Appointments;

public sealed record AppointmentEmployeeOption(Guid Id, string Code, string FullName);

public sealed record AppointmentHistoryEntry(
    Guid Id,
    string EventType,
    Guid ActorMemberId,
    DateTimeOffset OccurredAt,
    string? Reason,
    string? PreviousStatus,
    string NewStatus,
    Guid? PreviousEmployeeId,
    Guid? NewEmployeeId,
    DateTimeOffset? PreviousStartAt,
    DateTimeOffset NewStartAt);

public sealed record AppointmentView(
    Guid Id,
    Guid OrganizationId,
    Guid BranchId,
    Guid CustomerId,
    Guid? EmployeeId,
    string Status,
    DateTimeOffset StartAt,
    DateTimeOffset ServiceEndAt,
    DateTimeOffset CleanupEndAt,
    int DurationMinutes,
    int CleanupMinutes,
    string? Notes,
    Guid RequestId,
    Guid CreatedByMemberId,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    long Version,
    Guid[] ServiceIds,
    IReadOnlyList<AppointmentHistoryEntry> History);

public sealed record AppointmentRecord(
    Guid Id,
    Guid OrganizationId,
    Guid BranchId,
    Guid CustomerId,
    Guid? EmployeeId,
    string Status,
    DateTimeOffset StartAt,
    DateTimeOffset ServiceEndAt,
    DateTimeOffset CleanupEndAt,
    int DurationMinutes,
    int CleanupMinutes,
    string? Notes,
    Guid RequestId,
    Guid CreatedByMemberId,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    long Version,
    Guid[] ServiceIds);

public sealed record AppointmentClusterItem(
    Guid AppointmentId,
    Guid? EmployeeId,
    DateTimeOffset StartUtc,
    DateTimeOffset CleanupEndUtc,
    int DurationMinutes,
    Guid[] ServiceIds);

public sealed record AppointmentInsert(
    Guid OrganizationId,
    Guid BranchId,
    Guid Id,
    Guid CustomerId,
    Guid? EmployeeId,
    string Status,
    DateTimeOffset StartAt,
    DateTimeOffset ServiceEndAt,
    DateTimeOffset CleanupEndAt,
    int DurationMinutes,
    int CleanupMinutes,
    string? Notes,
    Guid RequestId,
    Guid CreatedByMemberId,
    DateTimeOffset Now,
    Guid[] ServiceIds);

public sealed record AppointmentUpdate(
    Guid OrganizationId,
    Guid BranchId,
    Guid Id,
    long ExpectedVersion,
    Guid? EmployeeId,
    string Status,
    DateTimeOffset StartAt,
    DateTimeOffset ServiceEndAt,
    DateTimeOffset CleanupEndAt,
    int DurationMinutes,
    int CleanupMinutes,
    DateTimeOffset Now,
    Guid[]? ReplaceServiceIds);

public sealed record AppointmentHistoryInsert(
    Guid OrganizationId,
    Guid BranchId,
    Guid Id,
    Guid AppointmentId,
    string EventType,
    Guid ActorMemberId,
    DateTimeOffset OccurredAt,
    string? Reason,
    string? PreviousStatus,
    string NewStatus,
    Guid? PreviousEmployeeId,
    Guid? NewEmployeeId,
    DateTimeOffset? PreviousStartAt,
    DateTimeOffset NewStartAt);

public interface IAppointmentTransaction
{
    Task<AppointmentView?> FindByRequestIdAsync(Guid organizationId, Guid branchId, Guid requestId, CancellationToken ct);
    Task<AppointmentRecord?> GetForUpdateAsync(Guid organizationId, Guid branchId, Guid appointmentId, CancellationToken ct);
    Task<IReadOnlyList<AppointmentClusterItem>> LoadOverlapClusterAsync(
        Guid organizationId,
        Guid branchId,
        DateTimeOffset startUtc,
        DateTimeOffset cleanupEndUtc,
        CancellationToken ct);
    Task<OperationResult<AppointmentView>> InsertAsync(
        AppointmentInsert appointment,
        AppointmentHistoryInsert history,
        CancellationToken ct);
    Task<OperationResult<AppointmentView>> UpdateAsync(
        AppointmentUpdate update,
        AppointmentHistoryInsert history,
        CancellationToken ct);
}

public interface IAppointmentStore
{
    Task<TimeZoneInfo?> GetBranchTimeZoneAsync(Guid organizationId, Guid branchId, CancellationToken ct);
    Task<IReadOnlyList<AppointmentClusterItem>> LoadOverlapClusterReadOnlyAsync(
        Guid organizationId,
        Guid branchId,
        DateTimeOffset startUtc,
        DateTimeOffset cleanupEndUtc,
        CancellationToken ct);
    Task<IReadOnlyList<AppointmentEmployeeOption>> GetEmployeeOptionsAsync(
        Guid organizationId,
        Guid[] employeeIds,
        CancellationToken ct);
    Task<AppointmentView?> GetByIdAsync(
        Guid organizationId,
        Guid branchId,
        Guid appointmentId,
        Guid? ownMemberId,
        CancellationToken ct);
    Task<OperationResult<T>> ExecuteBranchLockedAsync<T>(
        Guid organizationId,
        Guid branchId,
        Func<IAppointmentTransaction, Task<OperationResult<T>>> work,
        CancellationToken ct);
}
