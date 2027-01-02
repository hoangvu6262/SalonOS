using SalonOS.Application.Common;

namespace SalonOS.Application.Abstractions.Appointments;

public sealed record AppointmentEmployeeOption(Guid Id, string Code, string FullName);

public sealed record AppointmentServiceSummary(Guid Id, string Name);

public sealed record AppointmentSummary(
    Guid Id,
    Guid CustomerId,
    string CustomerCode,
    string CustomerName,
    Guid? EmployeeId,
    string? EmployeeCode,
    string? EmployeeName,
    string Status,
    DateTimeOffset StartAt,
    DateTimeOffset ServiceEndAt,
    DateTimeOffset CleanupEndAt,
    string LocalStart,
    string LocalServiceEnd,
    string LocalCleanupEnd,
    int DurationMinutes,
    int CleanupMinutes,
    IReadOnlyList<AppointmentServiceSummary> Services,
    string? Notes,
    long Version);

public sealed record AppointmentListFilter(
    DateTimeOffset WindowStartUtc,
    DateTimeOffset WindowEndUtc,
    Guid? EmployeeId,
    string[]? Statuses,
    bool UnassignedOnly,
    bool IncludeCancelled);

public sealed record PagedAppointmentsResult(
    IReadOnlyList<AppointmentSummary> Items,
    int Page,
    int PageSize,
    int TotalCount,
    string BranchTimeZone);

public sealed record CalendarAppointmentsResult(
    IReadOnlyList<AppointmentSummary> Items,
    string BranchTimeZone);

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
    IReadOnlyList<AppointmentHistoryEntry> History,
    string CustomerCode = "",
    string CustomerName = "",
    string? EmployeeCode = null,
    string? EmployeeName = null,
    IReadOnlyList<AppointmentServiceSummary>? Services = null,
    string LocalStart = "",
    string LocalServiceEnd = "",
    string LocalCleanupEnd = "",
    string BranchTimeZone = "",
    Guid? BookingSourceId = null);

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
    Guid[] ServiceIds,
    long? WorkRevision = null);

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
    Guid[] ServiceIds,
    Guid? BookingSourceId = null);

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
    Task<PagedAppointmentsResult> ListAsync(
        Guid organizationId,
        Guid branchId,
        AppointmentListFilter filter,
        Guid? ownMemberId,
        int page,
        int pageSize,
        TimeZoneInfo branchTimeZone,
        CancellationToken ct);
    Task<CalendarAppointmentsResult> ListCalendarAsync(
        Guid organizationId,
        Guid branchId,
        AppointmentListFilter filter,
        Guid? ownMemberId,
        TimeZoneInfo branchTimeZone,
        CancellationToken ct);
    Task<IReadOnlyList<AppointmentSummary>> ListUnassignedAsync(
        Guid organizationId,
        Guid branchId,
        DateTimeOffset? windowStartUtc,
        DateTimeOffset? windowEndUtc,
        TimeZoneInfo branchTimeZone,
        CancellationToken ct);
    Task<OperationResult<T>> ExecuteBranchLockedAsync<T>(
        Guid organizationId,
        Guid branchId,
        Func<IAppointmentTransaction, Task<OperationResult<T>>> work,
        CancellationToken ct);
}
