using SalonOS.Application.Abstractions.Appointments;
using SalonOS.Domain.Availability;

namespace SalonOS.Application.Appointments;

public sealed record InlineCustomerInput(string FullName, string? Phone, string? Email);

public sealed record CheckAppointmentInput(
    Guid OrganizationId,
    Guid BranchId,
    DateTime LocalStart,
    DateTime? LocalEnd,
    Guid[] ServiceIds,
    Guid? EmployeeId,
    Guid? ExcludeAppointmentId = null);

public static class UnavailableEmployeeReason
{
    public const string NotQualified = "not_qualified";
    public const string OutsideWorkingHours = "outside_working_hours";
    public const string SlotConflict = "slot_conflict";
    public const string HoldConflict = "hold_conflict";
}

public sealed record UnavailableEmployeeOption(Guid Id, string Code, string FullName, string Reason);

public sealed record CheckAppointmentResult(
    IReadOnlyList<AppointmentEmployeeOption> EligibleEmployees,
    bool HasUnassignedPlace,
    VisitWindow Window,
    IReadOnlyList<UnavailableEmployeeOption>? UnavailableEmployees = null);

public sealed record ListAppointmentsInput(
    Guid OrganizationId,
    Guid BranchId,
    DateOnly FromDate,
    DateOnly ToDate,
    Guid? EmployeeId,
    string[]? Statuses,
    bool UnassignedOnly,
    bool IncludeCancelled,
    int Page,
    int PageSize);

public sealed record CalendarAppointmentsInput(
    Guid OrganizationId,
    Guid BranchId,
    DateOnly FromDate,
    DateOnly ToDate,
    Guid? EmployeeId,
    string[]? Statuses,
    bool UnassignedOnly,
    bool IncludeCancelled);

public sealed record ListUnassignedAppointmentsInput(
    Guid OrganizationId,
    Guid BranchId,
    DateOnly? FromDate,
    DateOnly? ToDate);

public sealed record CreateAppointmentInput(
    Guid OrganizationId,
    Guid BranchId,
    Guid RequestId,
    Guid? CustomerId,
    InlineCustomerInput? Customer,
    Guid? EmployeeId,
    DateTime LocalStart,
    DateTime? LocalEnd,
    Guid[] ServiceIds,
    bool Confirm,
    string? Notes,
    Guid? BookingSourceId = null);

public sealed record ScheduleCreateCommand(
    Guid OrganizationId,
    Guid BranchId,
    Guid ActorMemberId,
    Guid RequestId,
    Guid CustomerId,
    Guid? EmployeeId,
    DateTime LocalStart,
    DateTime? LocalEnd,
    Guid[] ServiceIds,
    bool Confirm,
    string? Notes,
    Guid? BookingSourceId = null);

public interface IScheduleChange
{
    Guid OrganizationId { get; }
    Guid BranchId { get; }
    Guid AppointmentId { get; }
    long ExpectedVersion { get; }
    Guid? RequestId { get; }
    long? ExpectedRevision { get; }
}

public sealed record MoveAppointmentInput(
    Guid OrganizationId,
    Guid BranchId,
    Guid AppointmentId,
    long ExpectedVersion,
    DateTime LocalStart,
    DateTime? LocalEnd,
    Guid[]? ServiceIds,
    Guid? RequestId = null,
    long? ExpectedRevision = null) : IScheduleChange;

public sealed record AssignAppointmentInput(
    Guid OrganizationId,
    Guid BranchId,
    Guid AppointmentId,
    long ExpectedVersion,
    Guid EmployeeId,
    bool Confirm,
    Guid? RequestId = null,
    long? ExpectedRevision = null) : IScheduleChange;

public sealed record ConfirmAppointmentInput(
    Guid OrganizationId,
    Guid BranchId,
    Guid AppointmentId,
    long ExpectedVersion);

public sealed record CancelAppointmentInput(
    Guid OrganizationId,
    Guid BranchId,
    Guid AppointmentId,
    long ExpectedVersion,
    string? Reason);
