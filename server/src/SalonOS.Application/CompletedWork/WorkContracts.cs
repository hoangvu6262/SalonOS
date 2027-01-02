namespace SalonOS.Application.CompletedWork;

public sealed record WorkKey(Guid OrganizationId, Guid BranchId, Guid AppointmentId);
public sealed record SourceTerms(Guid Id, string Name, string FixedFee, string? Currency, string Percentage);
public sealed record PaidLine(Guid MethodId, string MethodName, string MethodPercentage, string Amount);
public sealed record WorkRevision(long Revision, long AppointmentVersion, Guid EmployeeId, Guid ActorMemberId,
    DateTimeOffset SubmittedAt, DateTimeOffset StartAt, DateTimeOffset ServiceEndAt, string Currency,
    string Points, string Discount, string? Notes, SourceTerms Source, IReadOnlyList<PaidLine> Payments,
    string Paid, string SampleGross);
public sealed record WorkResult(bool CanManage, IReadOnlyList<WorkRevision> Revisions);

public sealed record WorkLineInput(Guid MethodId, string Amount);
public sealed record WorkInput(Guid RequestId, long ExpectedVersion, long? ExpectedRevision,
    Guid BookingSourceId, string Currency, string Points, string Discount, string? Notes,
    IReadOnlyList<WorkLineInput> Payments);
public sealed record WorkReceipt(long Revision);

public sealed record WorkGrant(Guid MemberId, bool CanManage);
public sealed record WorkRequest(Guid RequestId, string Identity);
public sealed record SavedRequest(string Identity, long Revision);
