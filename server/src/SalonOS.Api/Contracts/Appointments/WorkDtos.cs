using SalonOS.Application.CompletedWork;

namespace SalonOS.Api.Contracts.Appointments;

public sealed record WorkLineDto(Guid MethodId, string Amount);
public sealed record WorkDto(Guid RequestId, long ExpectedVersion, long? ExpectedRevision,
    Guid BookingSourceId, string Currency, string Points, string Discount, string? Notes, WorkLineDto[] Payments)
{
    public WorkInput ToInput() => new(RequestId, ExpectedVersion, ExpectedRevision, BookingSourceId,
        Currency, Points, Discount, Notes, Payments.Select(p =>
            p is null ? new WorkLineInput(Guid.Empty, "") : new WorkLineInput(p.MethodId, p.Amount)).ToArray());
}
