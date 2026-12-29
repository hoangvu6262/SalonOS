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

public sealed record CheckAppointmentResult(
    IReadOnlyList<AppointmentEmployeeOption> EligibleEmployees,
    bool HasUnassignedPlace,
    VisitWindow Window);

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
    string? Notes);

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
    string? Notes);

public sealed record MoveAppointmentInput(
    Guid OrganizationId,
    Guid BranchId,
    Guid AppointmentId,
    long ExpectedVersion,
    DateTime LocalStart,
    DateTime? LocalEnd,
    Guid[]? ServiceIds);

public sealed record AssignAppointmentInput(
    Guid OrganizationId,
    Guid BranchId,
    Guid AppointmentId,
    long ExpectedVersion,
    Guid EmployeeId,
    bool Confirm);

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
