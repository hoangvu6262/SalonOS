using SalonOS.Application.Common;
using SalonOS.Domain.Availability;
using SalonOS.Domain.Services;

namespace SalonOS.Application.Availability.CheckVisit;

public sealed record VisitStaff(Guid Id, Guid[] Services, WorkingPeriod[] Week, WorkingPeriod[]? Replacement);
public sealed record VisitInput(Guid OrganizationId, Guid BranchId, DateTime LocalStart, Guid[] ServiceIds,
    Guid? EmployeeId);
public sealed record VisitData(TimeZoneInfo Zone, OfferingTime[] Lines, int? BranchBuffer, int OrganizationBuffer,
    VisitStaff[] Staff);
public sealed record VisitResult(Guid[] EmployeeIds, VisitWindow Window);
public sealed record VisitInspection(Guid[] EmployeeIds, VisitWindow Window, VisitStaff[] Staff);
public interface IVisitReader
{
    Task<VisitData?> LoadAsync(VisitInput input, CancellationToken ct);
}
public sealed class VisitQuery(IVisitReader reader)
{
    public static Guid[] Eligible(IEnumerable<VisitStaff> staff, Guid[] ids, Guid? named,
        VisitWindow window, TimeZoneInfo zone) =>
        staff.Where(s => (named == null || named == s.Id) && ids.All(id => s.Services.Contains(id)) &&
            VisitEligibility.Fits(window, s.Replacement ?? s.Week, zone)).Select(s => s.Id).Distinct().ToArray();

    public async Task<OperationResult<VisitResult>> CheckAsync(VisitInput input, int? emailMinutes, CancellationToken ct) =>
        (await InspectAsync(input, emailMinutes, ct)).Map(r => new VisitResult(r.EmployeeIds, r.Window));

    public async Task<OperationResult<VisitInspection>> InspectAsync(VisitInput input, int? emailMinutes, CancellationToken ct)
    {
        static OperationResult<VisitInspection> Invalid(string code) =>
            OperationResult<VisitInspection>.Failure(new(code, "Check the visit details.", ErrorKind.Validation));
        var ids = input.ServiceIds;
        if (input.LocalStart == default || input.LocalStart.Date == DateTime.MaxValue.Date) return Invalid("invalid_local_time");
        if (ids == null || ids.Length == 0 || ids.Distinct().Count() != ids.Length) return Invalid("invalid_services");
        VisitData? data;
        try { data = await reader.LoadAsync(input, ct); }
        catch (TimeZoneNotFoundException) { return Invalid("invalid_time_zone"); }
        catch (InvalidTimeZoneException) { return Invalid("invalid_time_zone"); }
        if (data == null || data.Lines.Length != ids.Length) return Invalid("unavailable_service");
        try
        {
            var timing = VisitTiming.Calculate(data.Lines, emailMinutes, data.BranchBuffer, data.OrganizationBuffer);
            if (timing == null) return Invalid("missing_duration");
            var window = VisitEligibility.Window(input.LocalStart, data.Zone, timing);
            return OperationResult<VisitInspection>.Success(new(
                Eligible(data.Staff, ids, input.EmployeeId, window, data.Zone), window, data.Staff));
        }
        catch (OverflowException) { return Invalid("invalid_duration"); }
        catch (ArgumentException) { return Invalid("invalid_local_time"); }
    }
}
