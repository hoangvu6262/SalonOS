using SalonOS.Application.Appointments;

namespace SalonOS.Api.Contracts.Appointments;

public sealed record InlineCustomerDto(string FullName, string? Phone, string? Email);

public sealed record CheckAppointmentDto(
    DateTime LocalStart,
    DateTime? LocalEnd,
    Guid[] ServiceIds,
    Guid? EmployeeId,
    Guid? ExcludeAppointmentId = null);

public sealed record CreateAppointmentDto(
    Guid RequestId,
    Guid? CustomerId,
    InlineCustomerDto? Customer,
    Guid? EmployeeId,
    DateTime LocalStart,
    DateTime? LocalEnd,
    Guid[] ServiceIds,
    bool Confirm,
    string? Notes,
    Guid? BookingSourceId = null)
{
    public CreateAppointmentInput ToInput(Guid organizationId, Guid branchId) => new(
        organizationId,
        branchId,
        RequestId,
        CustomerId,
        Customer is null ? null : new InlineCustomerInput(Customer.FullName, Customer.Phone, Customer.Email),
        EmployeeId,
        LocalStart,
        LocalEnd,
        ServiceIds,
        Confirm,
        Notes,
        BookingSourceId);
}

public sealed record MoveAppointmentDto(
    long ExpectedVersion,
    DateTime LocalStart,
    DateTime? LocalEnd,
    Guid[]? ServiceIds,
    Guid? RequestId = null,
    long? ExpectedRevision = null);

public sealed record AssignAppointmentDto(
    long ExpectedVersion,
    Guid EmployeeId,
    bool Confirm,
    Guid? RequestId = null,
    long? ExpectedRevision = null);

public sealed record ConfirmAppointmentDto(long ExpectedVersion);

public sealed record CancelAppointmentDto(long ExpectedVersion, string? Reason);
